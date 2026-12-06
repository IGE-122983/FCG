using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Visual da nebulosa difusa inicial (símbolos n / Nv), composto por partículas grandes de bruma
    // e grãos de pó distribuídos segundo uma distribuição normal achatada em Y.
    public class Nuvem : MonoBehaviour
    {
        private static readonly string[] CoresBruma = { "#5b4bd6", "#9a4bd6", "#d66a4b", "#3f6bd6" };
        private static readonly string[] CoresPo = { "#8f7bff", "#c58bff", "#ff9a6b", "#6f9bff", "#ffffff" };

        [Header("Forma")]
        [Tooltip("Raio aproximado da nuvem (unidades do mundo). Ex.: 3.5 × r.")]
        public float raio = 14f;

        [Tooltip("Achatamento vertical: 1 = esfera, valores menores = mais achatada.")]
        [Range(0.2f, 1f)] public float achatamento = 0.55f;

        [Header("Partículas")]
        public int particulasBruma = 380;
        public int particulasPo = 3500;

        [Header("Animação")]
        [Tooltip("Velocidade de rotação em graus por segundo.")]
        public float velocidadeRotacao = 3f;

        private bool construida = false;

        private void Start()
        {
            if (!construida) Construir();
        }

        private void Update()
        {
            transform.Rotate(0f, -velocidadeRotacao * Time.deltaTime, 0f, Space.Self);
        }

        /// <summary>Define o raio e (re)constrói a nuvem.</summary>
        public void Configurar(float raioNuvem)
        {
            raio = raioNuvem;
            Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);

            var bruma = VisualUtils.CriarSistema(transform, "Bruma",
                VisualUtils.MaterialParticulas(true), particulasBruma);
            var pBruma = new ParticleSystem.Particle[particulasBruma];
            for (int i = 0; i < particulasBruma; i++)
            {
                Color cor = VisualUtils.Hex(CoresBruma[Random.Range(0, CoresBruma.Length)], 0.06f);
                pBruma[i] = VisualUtils.Particula(PosicaoAleatoria(), cor, raio * 0.37f);
            }
            VisualUtils.Preencher(bruma, pBruma);

            var po = VisualUtils.CriarSistema(transform, "Po",
                VisualUtils.MaterialParticulas(true), particulasPo);
            var pPo = new ParticleSystem.Particle[particulasPo];
            for (int i = 0; i < particulasPo; i++)
            {
                Color cor = VisualUtils.Hex(CoresPo[Random.Range(0, CoresPo.Length)], 0.45f);
                float tamanho = raio * Random.Range(0.008f, 0.016f);
                pPo[i] = VisualUtils.Particula(PosicaoAleatoria(), cor, tamanho);
            }
            VisualUtils.Preencher(po, pPo);

            construida = true;
        }

        // Desvio padrão de 45% do raio em X/Z e reduzido em Y pelo achatamento
        private Vector3 PosicaoAleatoria()
        {
            float s = raio * 0.45f;
            return new Vector3(
                VisualUtils.Gauss() * s,
                VisualUtils.Gauss() * s * achatamento,
                VisualUtils.Gauss() * s);
        }
    }
}
