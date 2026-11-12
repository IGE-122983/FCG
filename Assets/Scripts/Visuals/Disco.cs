// =====================================================================
//  Disco.cs  —  símbolos  d3 d2 d1  (Disco protoplanetário)
//  Variação escolhida: V2 "Gás quente em gradiente".
//
//  Um anel achatado de partículas à volta da estrela. A cor depende
//  da distância ao centro, para mostrar a temperatura:
//      branco-amarelo (quente) -> laranja -> vermelho -> roxo (frio)
//  As partículas rodam com "rotação diferencial": as de dentro andam
//  mais depressa do que as de fora (como num disco real).
//
//  O mesmo script serve para d3, d2 e d1: só mudam os raios.
//  O enunciado diz que o raio exterior diminui com o subscrito, por
//  isso o intérprete passa um raio exterior menor para d2 e d1.
//
//  Como usar (exemplo: raio exterior = (k + 0.5) × r):
//      var go = new GameObject("d" + k);
//      go.AddComponent<Disco>().Configurar(raioInterior, (k + 0.5f) * r);
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class Disco : MonoBehaviour
    {
        [Header("Forma")]
        public float raioInterior = 1.6f;
        public float raioExterior = 14f;
        [Tooltip("Espessura vertical (desvio em Y).")]
        public float espessura = 0.1f;

        [Header("Partículas")]
        public int particulas = 5000;
        public float tamanhoParticula = 0.1f;

        [Header("Animação")]
        [Tooltip("Velocidade da rotação diferencial.")]
        public float velocidade = 2.2f;

        // Gradiente de temperatura (do centro para a borda)
        private static readonly string[] Gradiente = { "#fff2c0", "#ff8a3a", "#c0305a", "#5a3ab0" };

        private ParticleSystem sistema;
        private ParticleSystem.Particle[] p;
        private float[] raio, angulo, altura;
        private bool construido = false;

        public void Configurar(float interior, float exterior)
        {
            // Garante que o interior é sempre o menor dos dois raios
            raioInterior = Mathf.Min(interior, exterior);
            raioExterior = Mathf.Max(interior, exterior);
            Construir();
        }

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);

            sistema = VisualUtils.CriarSistema(transform, "Disco", VisualUtils.MaterialParticulas(true), particulas);
            p = new ParticleSystem.Particle[particulas];
            raio = new float[particulas];
            angulo = new float[particulas];
            altura = new float[particulas];

            for (int i = 0; i < particulas; i++)
            {
                // Raio com distribuição uniforme na ÁREA do anel (senão o centro ficava mais denso)
                float ri2 = raioInterior * raioInterior, re2 = raioExterior * raioExterior;
                raio[i] = Mathf.Sqrt(ri2 + Random.value * (re2 - ri2));
                angulo[i] = Random.Range(0f, 2f * Mathf.PI);
                altura[i] = VisualUtils.Gauss() * espessura;

                float t = Mathf.InverseLerp(raioInterior, raioExterior, raio[i]); // 0 = dentro, 1 = fora
                p[i] = VisualUtils.Particula(Posicao(i), CorPorDistancia(t), tamanhoParticula);
            }
            VisualUtils.Preencher(sistema, p);
            construido = true;
        }

        private void Update()
        {
            if (!construido) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < p.Length; i++)
            {
                angulo[i] += dt * velocidade / Mathf.Pow(raio[i], 1.2f);   // dentro = mais rápido
                p[i].position = Posicao(i);
            }
            sistema.SetParticles(p, p.Length);
        }

        private Vector3 Posicao(int i)
        {
            return new Vector3(raio[i] * Mathf.Cos(angulo[i]), altura[i], raio[i] * Mathf.Sin(angulo[i]));
        }

        /// <summary>Interpola entre as 4 cores do gradiente (t entre 0 e 1).</summary>
        private static Color CorPorDistancia(float t)
        {
            float pos = t * (Gradiente.Length - 1);          // 0..3
            int i = Mathf.Min((int)pos, Gradiente.Length - 2);
            Color c = Color.Lerp(VisualUtils.Hex(Gradiente[i]), VisualUtils.Hex(Gradiente[i + 1]), pos - i);
            c.a = 0.5f;
            return c;
        }
    }
}
