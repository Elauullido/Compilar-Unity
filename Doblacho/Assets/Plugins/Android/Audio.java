package com.elauullido.doblacho;

import android.media.MediaCodec;
import android.media.MediaExtractor;
import android.media.MediaFormat;
import java.io.*;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;

// Saca el audio de un video (sin reproducirlo) como PCM mono de 16 bits a 16 kHz
public class Audio {
    public static volatile String estado; // null = trabajando, "ok" o el error
    private static final int HZ = 16000;

    public static void decodificar(final String video, final String salida) {
        estado = null;
        new Thread(new Runnable() { public void run() {
            try { leer(video, salida); estado = "ok"; }
            catch (Throwable e) { estado = "error: " + e; }
        }}).start();
    }

    public static void leer(String video, String salida) throws Exception {
        MediaExtractor ex = new MediaExtractor();
        MediaCodec codec = null;
        OutputStream f = null;
        try {
            ex.setDataSource(video);
            MediaFormat formato = null;
            for (int i = 0; i < ex.getTrackCount(); i++) {
                MediaFormat m = ex.getTrackFormat(i);
                if (m.getString(MediaFormat.KEY_MIME).startsWith("audio/")) { ex.selectTrack(i); formato = m; break; }
            }
            if (formato == null) throw new IOException("el video no tiene audio");
            codec = MediaCodec.createDecoderByType(formato.getString(MediaFormat.KEY_MIME));
            codec.configure(formato, null, null, 0);
            codec.start();
            f = new BufferedOutputStream(new FileOutputStream(salida), 65536);
            int hz = formato.getInteger(MediaFormat.KEY_SAMPLE_RATE), canales = formato.getInteger(MediaFormat.KEY_CHANNEL_COUNT);
            boolean flotante = false, finEntrada = false;
            long fase = 0, maximo = HZ * 900L, escritas = 0;
            float suma = 0;
            int cuantas = 0;
            MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
            long ultimo = System.currentTimeMillis();
            while (escritas < maximo) {
                if (!finEntrada) {
                    int i = codec.dequeueInputBuffer(5000);
                    if (i >= 0) {
                        int n = ex.readSampleData(codec.getInputBuffer(i), 0);
                        if (n < 0) { codec.queueInputBuffer(i, 0, 0, 0, MediaCodec.BUFFER_FLAG_END_OF_STREAM); finEntrada = true; }
                        else { codec.queueInputBuffer(i, 0, n, ex.getSampleTime(), 0); ex.advance(); }
                    }
                }
                int o = codec.dequeueOutputBuffer(info, 5000);
                if (o == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) {
                    MediaFormat s = codec.getOutputFormat();
                    hz = s.getInteger(MediaFormat.KEY_SAMPLE_RATE);
                    canales = s.getInteger(MediaFormat.KEY_CHANNEL_COUNT);
                    flotante = s.containsKey("pcm-encoding") && s.getInteger("pcm-encoding") == 4;
                } else if (o >= 0) {
                    ultimo = System.currentTimeMillis();
                    ByteBuffer b = codec.getOutputBuffer(o).order(ByteOrder.nativeOrder());
                    b.position(info.offset);
                    b.limit(info.offset + info.size);
                    int porMuestra = (flotante ? 4 : 2) * canales;
                    while (b.remaining() >= porMuestra) {
                        float v = 0;
                        for (int c = 0; c < canales; c++) v += flotante ? b.getFloat() : b.getShort() / 32768f;
                        suma += v / canales;
                        cuantas++;
                        fase += HZ;
                        if (fase >= hz) {
                            float m = Math.max(-1, Math.min(1, suma / cuantas));
                            int s = (int) (m * 32767);
                            while (fase >= hz) { fase -= hz; f.write(s & 255); f.write((s >> 8) & 255); escritas++; }
                            suma = 0;
                            cuantas = 0;
                        }
                    }
                    codec.releaseOutputBuffer(o, false);
                    if ((info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) break;
                } else if (System.currentTimeMillis() - ultimo > 20000) throw new IOException("el decodificador no responde");
            }
        } finally {
            if (f != null) f.close();
            if (codec != null) codec.release();
            ex.release();
        }
    }
}
