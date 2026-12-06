using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Visual da proto-estrela (símbolos p / Eb): núcleo laranja sem iluminação, halo de brilho,
    // casulo de gás que cai em espiral para o núcleo e Point Light fraca para iluminar o disco.
    public class ProtoEstrela : MonoBehaviour
    {
        private const float RaioReferencia = 1.3f;
        private static readonly string[] CoresCasulo = { "#8f7bff", "#c58bff", "#6f9bff", "#ff9a6b" };

        [Tooltip("Raio do núcleo em unidades do mundo.")]
        public float raio = 0.7f;

        [Tooltip("Número de partículas do casulo de gás.")]
        public int particulasCasulo = 1800;

        private Transform nucleo;
        private ParticleSystem casulo;
        private ParticleSystem.Particle[] particulas;
        private float[] u, a, r; // Altura relativa (u), ângulo (a) e distância (r) de cada partícula
        private Light luz;
        private bool construida = false;

        private void Start()
        {
            if (!construida) Construir();
        }

        private void Update()
        {
            if (!construida) return;
            float dt = Time.deltaTime;

            nucleo.Rotate(0f, 12f * dt, 0f, Space.Self);

            // Cada partícula aproxima-se e roda mais depressa perto do núcleo
            for (int i = 0; i < particulas.Length; i++)
            {
                r[i] -= dt * (1.2f / r[i] + 0.2f);
                a[i] += dt * 1.2f / r[i];
                if (r[i] < 1.4f) r[i] = 7f; // Ao atingir o núcleo, reaparece na periferia
                particulas[i].position = PosicaoCasulo(i);
            }
            casulo.SetParticles(particulas, particulas.Length);
        }

        public void Configurar(float raioNucleo)
        {
            raio = raioNucleo;
            Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);
            transform.localScale = Vector3.one * (raio / RaioReferencia);

            var tex = Texturas.Manchas("#ff6a2e", new[] { "#ffb06a", "#e04a1a" }, 200);
            nucleo = VisualUtils.CriarEsfera(transform, "Nucleo", RaioReferencia,
                VisualUtils.MaterialSemLuz(tex, Color.white)).transform;

            VisualUtils.CriarBrilho(transform, "Brilho", VisualUtils.Hex("#ff6a2a", 0.6f), 6f);

            casulo = VisualUtils.CriarSistema(transform, "Casulo",
                VisualUtils.MaterialParticulas(true), particulasCasulo);
            particulas = new ParticleSystem.Particle[particulasCasulo];
            u = new float[particulasCasulo];
            a = new float[particulasCasulo];
            r = new float[particulasCasulo];
            for (int i = 0; i < particulasCasulo; i++)
            {
                u[i] = Random.Range(-1f, 1f);
                a[i] = Random.Range(0f, 2f * Mathf.PI);
                r[i] = Random.Range(2f, 7f);
                Color cor = VisualUtils.Hex(CoresCasulo[Random.Range(0, CoresCasulo.Length)], 0.5f);
                particulas[i] = VisualUtils.Particula(PosicaoCasulo(i), cor, 0.062f);
            }
            VisualUtils.Preencher(casulo, particulas);

            var goLuz = new GameObject("Luz");
            goLuz.transform.SetParent(transform, false);
            luz = goLuz.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = VisualUtils.Hex("#ff7a40");
            luz.intensity = 1.2f;
            luz.range = raio * 40f; // O alcance da luz não é afetado pela escala do transform

            construida = true;
        }

        private Vector3 PosicaoCasulo(int i)
        {
            float k = Mathf.Sqrt(1f - u[i] * u[i]);
            return new Vector3(r[i] * k * Mathf.Cos(a[i]), r[i] * u[i] * 0.6f, r[i] * k * Mathf.Sin(a[i]));
        }
    }
}
