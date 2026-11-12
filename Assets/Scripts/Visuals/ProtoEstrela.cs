// =====================================================================
//  ProtoEstrela.cs  —  símbolo  p  (Proto-estrela)
//  Variação escolhida: V2 "Casulo de gás".
//
//  Composição:
//    1. Núcleo : esfera laranja SEM iluminação (brilha por si), com
//                manchas quentes. Mais pequena e mais vermelha do que
//                a estrela madura, para se distinguirem.
//    2. Brilho : halo laranja à volta do núcleo.
//    3. Casulo : restos da nuvem (cores da Nuvem V1) que caem em
//                espiral para o núcleo e reaparecem lá fora.
//    4. Luz    : Point Light laranja fraca (ilumina o disco à volta).
//
//  Tudo é construído numa escala "de referência" (núcleo com raio 1.3)
//  e depois o objeto é escalado para o raio pedido. Assim as
//  proporções ficam sempre iguais, seja qual for o tamanho.
//
//  Como usar:
//      var go = new GameObject("p");
//      go.AddComponent<ProtoEstrela>().Configurar(0.7f);
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class ProtoEstrela : MonoBehaviour
    {
        [Tooltip("Raio do núcleo em unidades do mundo.")]
        public float raio = 0.7f;

        [Tooltip("Número de partículas do casulo de gás.")]
        public int particulasCasulo = 1800;

        private const float RaioReferencia = 1.3f;   // raio do núcleo na escala de construção

        private static readonly string[] CoresCasulo = { "#8f7bff", "#c58bff", "#6f9bff", "#ff9a6b" };

        private Transform nucleo;
        private ParticleSystem casulo;
        private ParticleSystem.Particle[] particulas;
        // estado de cada partícula do casulo: altura relativa (u), ângulo (a) e distância (r)
        private float[] u, a, r;
        private Light luz;
        private bool construida = false;

        public void Configurar(float raioNucleo)
        {
            raio = raioNucleo;
            Construir();
        }

        private void Start()
        {
            if (!construida) Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);
            transform.localScale = Vector3.one * (raio / RaioReferencia);

            // ---- 1. Núcleo ----
            var tex = Texturas.Manchas("#ff6a2e", new[] { "#ffb06a", "#e04a1a" }, 200);
            nucleo = VisualUtils.CriarEsfera(transform, "Nucleo", RaioReferencia,
                VisualUtils.MaterialSemLuz(tex, Color.white)).transform;

            // ---- 2. Brilho ----
            VisualUtils.CriarBrilho(transform, "Brilho", VisualUtils.Hex("#ff6a2a", 0.6f), 6f);

            // ---- 3. Casulo de gás ----
            casulo = VisualUtils.CriarSistema(transform, "Casulo",
                VisualUtils.MaterialParticulas(true), particulasCasulo);
            particulas = new ParticleSystem.Particle[particulasCasulo];
            u = new float[particulasCasulo];
            a = new float[particulasCasulo];
            r = new float[particulasCasulo];
            for (int i = 0; i < particulasCasulo; i++)
            {
                u[i] = Random.Range(-1f, 1f);                 // altura na "esfera" (-1 a 1)
                a[i] = Random.Range(0f, 2f * Mathf.PI);       // ângulo à volta do eixo Y
                r[i] = Random.Range(2f, 7f);                  // distância ao centro
                Color cor = VisualUtils.Hex(CoresCasulo[Random.Range(0, CoresCasulo.Length)], 0.5f);
                particulas[i] = VisualUtils.Particula(PosicaoCasulo(i), cor, 0.062f);
            }
            VisualUtils.Preencher(casulo, particulas);

            // ---- 4. Luz ----
            var goLuz = new GameObject("Luz");
            goLuz.transform.SetParent(transform, false);
            luz = goLuz.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = VisualUtils.Hex("#ff7a40");
            luz.intensity = 1.2f;
            luz.range = raio * 40f;   // o alcance da luz não é afetado pela escala

            construida = true;
        }

        private void Update()
        {
            if (!construida) return;
            float dt = Time.deltaTime;

            // Núcleo roda devagar
            nucleo.Rotate(0f, 12f * dt, 0f, Space.Self);

            // Casulo: cada partícula aproxima-se e gira mais depressa perto do centro
            for (int i = 0; i < particulas.Length; i++)
            {
                r[i] -= dt * (1.2f / r[i] + 0.2f);
                a[i] += dt * 1.2f / r[i];
                if (r[i] < 1.4f) r[i] = 7f;                   // chegou ao núcleo: volta lá para fora
                particulas[i].position = PosicaoCasulo(i);
            }
            casulo.SetParticles(particulas, particulas.Length);
        }

        /// <summary>Converte (u, a, r) numa posição 3D, com a esfera achatada em Y.</summary>
        private Vector3 PosicaoCasulo(int i)
        {
            float k = Mathf.Sqrt(1f - u[i] * u[i]);
            return new Vector3(r[i] * k * Mathf.Cos(a[i]), r[i] * u[i] * 0.6f, r[i] * k * Mathf.Sin(a[i]));
        }
    }
}
