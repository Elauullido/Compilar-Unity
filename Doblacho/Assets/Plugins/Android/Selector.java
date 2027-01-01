package com.elauullido.doblacho;

import android.app.Activity;
import android.app.Fragment;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.provider.OpenableColumns;
import java.io.*;

// Abre el selector de archivos de Android. El juego consulta "resultado".
@SuppressWarnings("deprecation")
public class Selector extends Fragment {
    public static volatile String resultado;
    private static String carpeta, origen, nombre, tipo;
    private static boolean guardando;

    public static void abrir(Activity a, String mime, String destino) {
        resultado = null; guardando = false; tipo = mime; carpeta = destino; lanzar(a);
    }

    public static void guardar(Activity a, String ruta, String sugerido, String mime) {
        resultado = null; guardando = true; tipo = mime; origen = ruta; nombre = sugerido; lanzar(a);
    }

    private static void lanzar(final Activity a) {
        a.runOnUiThread(new Runnable() { public void run() {
            a.getFragmentManager().beginTransaction().add(new Selector(), "selector").commitAllowingStateLoss();
        }});
    }

    @Override public void onCreate(Bundle b) {
        super.onCreate(b);
        if (b != null) return;
        try {
            Intent i = new Intent(guardando ? Intent.ACTION_CREATE_DOCUMENT : Intent.ACTION_OPEN_DOCUMENT);
            i.addCategory(Intent.CATEGORY_OPENABLE);
            i.setType(tipo);
            if (guardando) i.putExtra(Intent.EXTRA_TITLE, nombre);
            startActivityForResult(i, 77);
        } catch (Exception e) { terminar(""); }
    }

    @Override public void onActivityResult(int pedido, int codigo, Intent datos) {
        if (pedido != 77) return;
        if (codigo != Activity.RESULT_OK || datos == null || datos.getData() == null) { terminar(""); return; }
        final Uri uri = datos.getData();
        final Activity a = getActivity();
        new Thread(new Runnable() { public void run() {
            String r = "";
            try {
                if (guardando) {
                    copiar(new FileInputStream(origen), a.getContentResolver().openOutputStream(uri));
                    r = "ok";
                } else {
                    String n = "archivo";
                    Cursor c = a.getContentResolver().query(uri, null, null, null, null);
                    if (c != null) {
                        int col = c.getColumnIndex(OpenableColumns.DISPLAY_NAME);
                        if (c.moveToFirst() && col >= 0) n = c.getString(col);
                        c.close();
                    }
                    new File(carpeta).mkdirs();
                    File f = new File(carpeta, n.replaceAll("[/\\\\:]", "_"));
                    copiar(a.getContentResolver().openInputStream(uri), new FileOutputStream(f));
                    r = f.getAbsolutePath();
                }
            } catch (Exception e) { r = ""; }
            resultado = r;
        }}).start();
        quitar();
    }

    private void terminar(String r) { resultado = r; quitar(); }

    private void quitar() {
        if (getFragmentManager() != null) getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
    }

    private static void copiar(InputStream de, OutputStream a) throws IOException {
        try {
            byte[] b = new byte[65536];
            for (int n; (n = de.read(b)) > 0; ) a.write(b, 0, n);
        } finally { de.close(); a.close(); }
    }
}
