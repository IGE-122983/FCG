// =====================================================================
//  Anel.cs  —  símbolo  D  (Disco planetário / anel)
//  Variação escolhida: V2 "Anel de rochas".
//
//  Centenas de pequenas rochas 3D irregulares a orbitar na órbita de
//  raio r·i. Mostra material sólido a juntar-se antes de formar o
//  planetesimal.
//
//  Para ser leve, todas as rochas usam a MESMA malha e o MESMO
//  material, e são desenhadas de uma só vez com GPU Instancing
//  (Graphics.DrawMeshInstanced). Cada rocha guarda só a sua matriz
//  (posição + rotação + escala) relativa ao anel.
//
//  Como usar:
//      var go = new GameObject("D");
//      go.AddComponent<Anel>().Configurar(r * i);
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class Anel : MonoBehaviour
    {
        [Header("Forma")]
        [Tooltip("Raio da órbita onde está o anel (r · i).")]
        public float raioOrbita = 4f;
        [Tooltip("Largura do anel (desvio do raio).")]
        public float largura = 0.3f;
        [Tooltip("Espessura vertical.")]
        public float espessura = 0.08f;

        [Header("Rochas")]
        [Range(1, 1023)] public int numeroRochas = 600;   // 1023 é o máximo por chamada de instancing
        public float tamanhoRocha = 0.12f;

        [Header("Animação")]
        [Tooltip("Velocidade de rotação do anel em graus por segundo.")]
        public float velocidade = 8f;

        [Header("Transição (controlado pelo Planet.cs)")]
        [Tooltip("0 = rochas ainda espalhadas e invisíveis, 1 = anel formado.")]
        [Range(0f, 1f)] public float formacao = 1f;
        [Tooltip("0 = anel normal, 1 = todas as rochas juntas num só ponto (o planetesimal).")]
        [Range(0f, 1f)] public float agrupar = 0f;
        [Tooltip("Ângulo (em graus, no espaço do anel) onde as rochas se juntam.")]
        public float anguloAlvo = 0f;

        private Mesh malha;
        private Material material;
        private Matrix4x4[] locais;    // matriz de cada rocha relativa ao anel
        private Matrix4x4[] mundo;     // matriz final (anel × rocha), recalculada a cada frame
        // Dados de cada rocha guardados à parte, para a transição poder mexer neles
        private float[] anguloRocha, desvioRocha, alturaRocha;
        private Quaternion[] rotacaoRocha;
        private Vector3[] escalaRocha;
        private bool construido = false;

        // Modo Fase 2 (R1): restringe as rochas estritamente a [raioInteriorExato, raioExteriorExato]
        private bool usarIntervaloExato = false;
        private float raioInteriorExato;
        private float raioExteriorExato;

        /// <summary>Configuração usada na Fase 1 (distribuição gaussiana centrada em raio).</summary>
        public void Configurar(float raio)
        {
            usarIntervaloExato = false;
            raioOrbita = raio;
            Construir();
        }

        /// <summary>
        /// Configuração usada na Fase 2 (R1): restringe todas as rochas ao intervalo
        /// [||t||, ||t|| + d_r] e escala o tamanho das rochas proporcionalmente à largura radial d_r.
        /// </summary>
        public void Configurar(float raioInterior, float raioExterior)
        {
            usarIntervaloExato = true;
            raioInteriorExato = Mathf.Max(0f, Mathf.Min(raioInterior, raioExterior));
            raioExteriorExato = Mathf.Max(raioInteriorExato, raioExterior);

            float dr = Mathf.Max(0.0001f, raioExteriorExato - raioInteriorExato);
            raioOrbita = 0.5f * (raioInteriorExato + raioExteriorExato);
            largura = 0.5f * dr;
            tamanhoRocha = Mathf.Clamp(dr * 0.15f, 0.002f, 0.12f);
            espessura = Mathf.Min(espessura, dr * 0.15f);
            Construir();
        }

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Construir()
        {
            // Uma rocha low-poly (faces planas), cor cinzento-acastanhada
            malha = VisualUtils.MalhaRocha(tamanhoRocha, 0.35f, Vector3.one, true);
            var tex = Texturas.Manchas("#9a8a78", new[] { "#7a6c5c", "#b0a08c" }, 60);
            material = VisualUtils.MaterialComLuz(tex, 0.05f);
            material.enableInstancing = true;

            locais = new Matrix4x4[numeroRochas];
            mundo = new Matrix4x4[numeroRochas];
            anguloRocha = new float[numeroRochas];
            desvioRocha = new float[numeroRochas];
            alturaRocha = new float[numeroRochas];
            rotacaoRocha = new Quaternion[numeroRochas];
            escalaRocha = new Vector3[numeroRochas];
            for (int i = 0; i < numeroRochas; i++)
            {
                anguloRocha[i] = Random.Range(0f, 2f * Mathf.PI);

                float rr;
                if (usarIntervaloExato)
                {
                    // Distribuição uniforme na área da coroa circular [raioInteriorExato, raioExteriorExato]
                    float ri2 = raioInteriorExato * raioInteriorExato;
                    float re2 = raioExteriorExato * raioExteriorExato;
                    rr = Mathf.Sqrt(ri2 + Random.value * (re2 - ri2));
                    desvioRocha[i] = rr - raioOrbita;
                }
                else
                {
                    desvioRocha[i] = VisualUtils.Gauss() * largura;
                    rr = raioOrbita + desvioRocha[i];
                }

                alturaRocha[i] = VisualUtils.Gauss() * espessura;
                rotacaoRocha[i] = Random.rotation;
                escalaRocha[i] = Vector3.one * Random.Range(0.4f, 1.6f);   // rochas de tamanhos variados

                float a = anguloRocha[i];
                Vector3 pos = new Vector3(rr * Mathf.Cos(a), alturaRocha[i], rr * Mathf.Sin(a));
                locais[i] = Matrix4x4.TRS(pos, rotacaoRocha[i], escalaRocha[i]);
            }
            construido = true;
        }

        private void Update()
        {
            if (!construido) return;

            // O anel roda inteiro sobre o eixo Y
            transform.Rotate(0f, -velocidade * Time.deltaTime, 0f, Space.Self);

            // Matriz final de cada rocha = matriz do anel no mundo × matriz local da rocha
            Matrix4x4 m = transform.localToWorldMatrix;
            bool emTransicao = formacao < 1f || agrupar > 0f;
            for (int i = 0; i < locais.Length; i++)
                mundo[i] = m * (emTransicao ? MatrizEmTransicao(i) : locais[i]);

            Graphics.DrawMeshInstanced(malha, 0, material, mundo, mundo.Length);
        }

        /// <summary>
        /// Matriz de uma rocha durante uma transição:
        ///  - formacao (0 a 1): as rochas vêm de mais longe e crescem até ao tamanho normal
        ///    (é o disco de gás a condensar em rochas);
        ///  - agrupar (0 a 1): as rochas deslizam ao longo da órbita até ao anguloAlvo
        ///    e encolhem, como se se colassem umas às outras (nasce o planetesimal).
        /// </summary>
        private Matrix4x4 MatrizEmTransicao(int i)
        {
            float a = anguloRocha[i];
            float desvio = desvioRocha[i] * (1f + 3f * (1f - formacao));   // espalhadas no início
            float escala = Mathf.SmoothStep(0f, 1f, formacao);

            if (agrupar > 0f)
            {
                // menor diferença de ângulo até ao alvo (entre -180 e 180 graus)
                float diferenca = Mathf.DeltaAngle(a * Mathf.Rad2Deg, anguloAlvo) * Mathf.Deg2Rad;
                a += diferenca * agrupar;
                desvio *= 1f - agrupar;
                escala *= 1f - Mathf.Clamp01((agrupar - 0.6f) / 0.4f);   // desaparecem dentro do corpo
            }

            float rr = raioOrbita + desvio;
            Vector3 pos = new Vector3(rr * Mathf.Cos(a), alturaRocha[i] * (1f - agrupar), rr * Mathf.Sin(a));
            return Matrix4x4.TRS(pos, rotacaoRocha[i], escalaRocha[i] * escala);
        }
    }
}
