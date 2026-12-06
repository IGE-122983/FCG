using System.IO;
using UnityEditor;
using UnityEngine;

// Utilitário de Editor para gerar um sprite circular com borda dourada em Assets/BotaoOrbital.png.
public class GeradorBotoesUI
{
    [MenuItem("Ferramentas/Gerar Sprite Botao Dourado")]
    public static void GerarSprite()
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 centro = new Vector2(size / 2f, size / 2f);
        float raioMax = size / 2f - 4f;

        Color corFundo = new Color(0.06f, 0.08f, 0.12f, 1f);   // Azul-escuro opaco para tapar a linha de trás
        Color corDourado = new Color(0.83f, 0.68f, 0.22f, 1f); // Dourado metálico

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), centro);
                Color pixel = Color.clear;

                if (dist <= raioMax)
                {
                    pixel = corFundo;

                    // Anel exterior dourado
                    if (dist >= raioMax - 5f && dist <= raioMax - 1.5f)
                        pixel = corDourado;
                    // Linha fina interior dourada
                    else if (dist >= raioMax - 12f && dist <= raioMax - 10f)
                        pixel = new Color(corDourado.r, corDourado.g, corDourado.b, 0.5f);
                    // Suavização da borda (anti-aliasing)
                    else if (dist > raioMax - 1.5f)
                        pixel.a = Mathf.Clamp01((raioMax - dist) / 1.5f);
                }

                tex.SetPixel(x, y, pixel);
            }
        }

        tex.Apply();
        string caminho = "Assets/BotaoOrbital.png";
        File.WriteAllBytes(caminho, tex.EncodeToPNG());
        AssetDatabase.Refresh();

        // Configura automaticamente como Sprite
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(caminho);
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }

        Debug.Log("Sprite criado em: " + caminho);
    }
}
