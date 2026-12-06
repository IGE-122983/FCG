using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Visual de um disco protoplanetário de gás quente (símbolos d3, d2, d1, G1), com gradiente
    // radial de temperatura (interior quente a exterior frio) e rotação diferencial.
    public class Disco : MonoBehaviour
    {
        // Gradiente de temperatura (do centro para a borda)
        private static readonly string[] Gradiente = { "#fff2c0", "#ff8a3a", "#c0305a", "#5a3ab0" };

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

        private ParticleSystem sistema;
        private ParticleSystem.Particle[] p;
        private float[] raio, angulo, altura;
        private bool construido = false;

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Update()
        {
            if (!construido) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < p.Length; i++)
            {
                angulo[i] += dt * velocidade / Mathf.Pow(raio[i], 1.2f); // Interior roda mais depressa
                p[i].position = Posicao(i);
            }
            sistema.SetParticles(p, p.Length);
        }

        public void Configurar(float interior, float exterior)
        {
            raioInterior = Mathf.Min(interior, exterior);
            raioExterior = Mathf.Max(interior, exterior);
            Construir();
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
                // Raio com distribuição uniforme na área do anel (evita acumulação excessiva no centro)
                float ri2 = raioInterior * raioInterior, re2 = raioExterior * raioExterior;
                raio[i] = Mathf.Sqrt(ri2 + Random.value * (re2 - ri2));
                angulo[i] = Random.Range(0f, 2f * Mathf.PI);
                altura[i] = VisualUtils.Gauss() * espessura;

                float t = Mathf.InverseLerp(raioInterior, raioExterior, raio[i]);
                p[i] = VisualUtils.Particula(Posicao(i), CorPorDistancia(t), tamanhoParticula);
            }
            VisualUtils.Preencher(sistema, p);
            construido = true;
        }

        private Vector3 Posicao(int i)
        {
            return new Vector3(raio[i] * Mathf.Cos(angulo[i]), altura[i], raio[i] * Mathf.Sin(angulo[i]));
        }

        private static Color CorPorDistancia(float t)
        {
            float pos = t * (Gradiente.Length - 1);
            int i = Mathf.Min((int)pos, Gradiente.Length - 2);
            Color c = Color.Lerp(VisualUtils.Hex(Gradiente[i]), VisualUtils.Hex(Gradiente[i + 1]), pos - i);
            c.a = 0.5f;
            return c;
        }
    }
}
