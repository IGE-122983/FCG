using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Gera proceduralmente em CPU as texturas equiretangulares (512x256, com wrap horizontal)
    // usadas por estrelas, planetas, proto-planetas, luas e nuvens.
    public static class Texturas
    {
        public const int Largura = 512;
        public const int Altura = 256;

        /// <summary>Fundo + manchas suaves de várias cores (+ fendas opcionais).</summary>
        public static Texture2D Manchas(string fundo, string[] cores, int quantidade, string corFenda = null, int fendas = 60)
        {
            var px = Novo(VisualUtils.Hex(fundo));
            for (int i = 0; i < quantidade; i++)
                Mancha(px, Random.Range(0, Largura), Random.Range(0, Altura), Random.Range(4f, 30f),
                    VisualUtils.Hex(cores[Random.Range(0, cores.Length)]), Random.Range(0.35f, 0.85f));
            if (corFenda != null)
                for (int k = 0; k < fendas; k++) Fenda(px, VisualUtils.Hex(corFenda));
            return Finalizar(px);
        }

        /// <summary>Textura só com fendas brilhantes sobre preto (para o canal de emissão).</summary>
        public static Texture2D SoFendas(string corFenda, int fendas = 60)
        {
            var px = Novo(Color.black);
            for (int k = 0; k < fendas; k++) Fenda(px, VisualUtils.Hex(corFenda));
            return Finalizar(px);
        }

        /// <summary>Superfície rochosa com crateras (fundo escuro + rebordo claro).</summary>
        public static Texture2D Crateras(string fundo, string escuro, string claro, int quantidade)
        {
            Color cBase = VisualUtils.Hex(fundo), cEsc = VisualUtils.Hex(escuro), cCla = VisualUtils.Hex(claro);
            var px = Novo(cBase);
            for (int i = 0; i < 400; i++)
                Mancha(px, Random.Range(0, Largura), Random.Range(0, Altura), Random.Range(2f, 8f),
                    Random.value < 0.5f ? cEsc : cCla, 0.2f);
            for (int i = 0; i < quantidade; i++)
            {
                float x = Random.Range(0, Largura), y = Random.Range(0, Altura), r = Random.Range(2f, 16f);
                Disco(px, x, y, r, cEsc, 0.6f);
                Disco(px, x - 1, y + 1, r, cCla, 0.5f, true);
            }
            return Finalizar(px);
        }

        /// <summary>Planeta tipo Terra: oceano, continentes e calotes polares.</summary>
        public static Texture2D Terra()
        {
            var px = Novo(VisualUtils.Hex("#1d4f8f"));
            string[] terra = { "#3f8a4a", "#5a9a4a", "#8a7a4a", "#2f6e3a" };
            for (int k = 0; k < 7; k++)
            {
                float x = Random.Range(0, Largura), y = Random.Range(50, Altura - 50);
                for (int i = 0; i < 40; i++)
                {
                    x += VisualUtils.Gauss() * 9f; y += VisualUtils.Gauss() * 6f;
                    Disco(px, x, y, Random.Range(6f, 18f), VisualUtils.Hex(terra[Random.Range(0, terra.Length)]), 1f);
                }
            }
            Color gelo = VisualUtils.Hex("#eef4f8");
            for (int y = 0; y < 14; y++)
                for (int x = 0; x < Largura; x++) { Misturar(px, x, y, gelo, 1f); Misturar(px, x, Altura - 1 - y, gelo, 1f); }
            return Finalizar(px);
        }

        /// <summary>Camada de nuvens: fundo transparente com tufos brancos.</summary>
        public static Texture2D Nuvens()
        {
            var px = Novo(new Color(1f, 1f, 1f, 0f));
            for (int i = 0; i < 160; i++)
                Mancha(px, Random.Range(0, Largura), Random.Range(20, Altura - 20), Random.Range(6f, 26f),
                    Color.white, 0.75f, 0.5f);
            return Finalizar(px);
        }

        private static Color[] Novo(Color fundo)
        {
            var px = new Color[Largura * Altura];
            for (int i = 0; i < px.Length; i++) px[i] = fundo;
            return px;
        }

        // Mistura a cor c no píxel (x,y) dando a volta em X para evitar costura na esfera
        private static void Misturar(Color[] px, int x, int y, Color c, float a)
        {
            if (y < 0 || y >= Altura) return;
            x = ((x % Largura) + Largura) % Largura;
            int i = y * Largura + x;
            px[i] = Color.Lerp(px[i], c, Mathf.Clamp01(a));
        }

        private static void Mancha(Color[] px, float cx, float cy, float r, Color c, float alfa, float achatamento = 1f)
        {
            int ry = Mathf.CeilToInt(r * achatamento);
            for (int dy = -ry; dy <= ry; dy++)
                for (int dx = -(int)r; dx <= r; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + (dy / achatamento) * (dy / achatamento)) / r;
                    if (d < 1f) Misturar(px, (int)cx + dx, (int)cy + dy, c, alfa * (1f - d));
                }
        }

        private static void Disco(Color[] px, float cx, float cy, float r, Color c, float alfa, bool soContorno = false)
        {
            for (int dy = -(int)r - 1; dy <= r + 1; dy++)
                for (int dx = -(int)r - 1; dx <= r + 1; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    bool dentro = soContorno ? Mathf.Abs(d - r) < 0.8f : d <= r;
                    if (dentro) Misturar(px, (int)cx + dx, (int)cy + dy, c, alfa);
                }
        }

        private static void Fenda(Color[] px, Color c)
        {
            float x = Random.Range(0f, Largura), y = Random.Range(0f, Altura);
            for (int passo = 0; passo < 8; passo++)
            {
                float nx = x + VisualUtils.Gauss() * 12f, ny = y + VisualUtils.Gauss() * 8f;
                for (float t = 0; t <= 1f; t += 0.08f)
                    Disco(px, Mathf.Lerp(x, nx, t), Mathf.Lerp(y, ny, t), 0.8f, c, 0.9f);
                x = nx; y = ny;
            }
        }

        private static Texture2D Finalizar(Color[] px)
        {
            var tex = new Texture2D(Largura, Altura, TextureFormat.RGBA32, true);
            tex.SetPixels(px);
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            tex.Apply();
            return tex;
        }
    }
}
