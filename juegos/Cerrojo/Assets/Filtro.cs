using UnityEngine;

public class Filtro : MonoBehaviour
{
    public Material material;
    void OnRenderImage(RenderTexture origen, RenderTexture destino)
    {
        if (material == null) Graphics.Blit(origen, destino);
        else { material.SetFloat("_T", Time.unscaledTime); Graphics.Blit(origen, destino, material); }
    }
}
