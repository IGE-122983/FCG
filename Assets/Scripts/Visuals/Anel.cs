using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Visual de um anel de rochas 3D irregulares (símbolos D / R1), desenhado com GPU Instancing
    // e com suporte a animação de condensação e agrupamento durante transições.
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
        [Range(1, 1023)] public int numeroRochas = 600; // 1023 é o limite por chamada de DrawMeshInstanced
        public float tamanhoRocha = 0.12f;

        [Header("Animação")]
        [Tooltip("Velocidade de rotação do anel em graus por segundo.")]
        public float velocidade = 8f;

        [Header("Transição")]
        [Tooltip("0 = rochas ainda espalhadas e invisíveis, 1 = anel formado.")]
        [Range(0f, 1f)] public float formacao = 1f;
        [Tooltip("0 = anel normal, 1 = todas as rochas juntas num só ponto (o planetesimal).")]
        [Range(0f, 1f)] public float agrupar = 0f;
        [Tooltip("Ângulo (em graus, no espaço do anel) onde as rochas se juntam.")]
        public float anguloAlvo = 0f;

        private Mesh malha;
        private Material material;
        private Matrix4x4[] locais; // Matriz de cada rocha relativa ao anel
        private Matrix4x4[] mundo;  // Matriz final (anel * rocha), recalculada a cada frame
        private float[] anguloRocha, desvioRocha, alturaRocha;
        private Quaternion[] rotacaoRocha;
        private Vector3[] escalaRocha;
        private bool construido = false;

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Update()
        {
            if (!construido) return;

            transform.Rotate(0f, -velocidade * Time.deltaTime, 0f, Space.Self);

            Matrix4x4 m = transform.localToWorldMatrix;
            bool emTransicao = formacao < 1f || agrupar > 0f;
            for (int i = 0; i < locais.Length; i++)
                mundo[i] = m * (emTransicao ? MatrizEmTransicao(i) : locais[i]);

            Graphics.DrawMeshInstanced(malha, 0, material, mundo, mundo.Length);
        }

        public void Configurar(float raio)
        {
            raioOrbita = raio;
            Construir();
        }

        private void Construir()
        {
            // Todas as rochas partilham a mesma malha e material para usar GPU Instancing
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
                desvioRocha[i] = VisualUtils.Gauss() * largura;
                alturaRocha[i] = VisualUtils.Gauss() * espessura;
                rotacaoRocha[i] = Random.rotation;
                escalaRocha[i] = Vector3.one * Random.Range(0.4f, 1.6f);

                float a = anguloRocha[i];
                float rr = raioOrbita + desvioRocha[i];
                Vector3 pos = new Vector3(rr * Mathf.Cos(a), alturaRocha[i], rr * Mathf.Sin(a));
                locais[i] = Matrix4x4.TRS(pos, rotacaoRocha[i], escalaRocha[i]);
            }

            construido = true;
        }

        // Calcula a matriz de uma rocha durante a condensação (formacao) ou coalescência (agrupar)
        private Matrix4x4 MatrizEmTransicao(int i)
        {
            float a = anguloRocha[i];
            float desvio = desvioRocha[i] * (1f + 3f * (1f - formacao)); // Espalhadas no início
            float escala = Mathf.SmoothStep(0f, 1f, formacao);

            if (agrupar > 0f)
            {
                float diferenca = Mathf.DeltaAngle(a * Mathf.Rad2Deg, anguloAlvo) * Mathf.Deg2Rad;
                a += diferenca * agrupar;
                desvio *= 1f - agrupar;
                escala *= 1f - Mathf.Clamp01((agrupar - 0.6f) / 0.4f); // Desaparecem dentro do planetesimal
            }

            float rr = raioOrbita + desvio;
            Vector3 pos = new Vector3(rr * Mathf.Cos(a), alturaRocha[i] * (1f - agrupar), rr * Mathf.Sin(a));
            return Matrix4x4.TRS(pos, rotacaoRocha[i], escalaRocha[i] * escala);
        }
    }
}
