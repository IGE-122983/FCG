// =====================================================================
//  Nuvem.cs  —  símbolo  n  (Nuvem de gás e poeira, axioma)
//  Variação escolhida: V1 "Nebulosa difusa".
//
//  A nuvem é feita com dois sistemas de partículas sobrepostos:
//    1. Bruma : poucas partículas MUITO grandes e quase transparentes,
//               que dão o volume difuso e a cor de fundo.
//    2. Pó    : muitas partículas pequenas e brilhantes, que dão o
//               detalhe e o "grão".
//  As posições seguem uma distribuição normal (Gauss), por isso o
//  centro é mais denso e as bordas esbatem-se naturalmente.
//  A nuvem é ligeiramente achatada em Y e roda devagar sobre si mesma.
//
//  Como usar (no intérprete da palavra):
//      var go = new GameObject("n");
//      go.AddComponent<Nuvem>().Configurar(3.5f * r);
//  O enunciado pede "dimensão proporcional ao maior r".
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class Nuvem : MonoBehaviour
    {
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

        // Paletas de cor (iguais às do mockup HTML)
        private static readonly string[] CoresBruma = { "#5b4bd6", "#9a4bd6", "#d66a4b", "#3f6bd6" };
        private static readonly string[] CoresPo = { "#8f7bff", "#c58bff", "#ff9a6b", "#6f9bff", "#ffffff" };

        private bool construida = false;

        /// <summary>Define o raio e (re)constrói a nuvem.</summary>
        public void Configurar(float raioNuvem)
        {
            raio = raioNuvem;
            Construir();
        }

        private void Start()
        {
            // Se ninguém chamou Configurar(), constrói com os valores do Inspector
            if (!construida) Construir();
        }

        private void Update()
        {
            // Rotação lenta em torno do eixo vertical
            transform.Rotate(0f, -velocidadeRotacao * Time.deltaTime, 0f, Space.Self);
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);

            // ---- 1. Bruma (grande e quase invisível, modo aditivo) ----
            var bruma = VisualUtils.CriarSistema(transform, "Bruma",
                VisualUtils.MaterialParticulas(true), particulasBruma);
            var pBruma = new ParticleSystem.Particle[particulasBruma];
            for (int i = 0; i < particulasBruma; i++)
            {
                Color cor = VisualUtils.Hex(CoresBruma[Random.Range(0, CoresBruma.Length)], 0.06f);
                pBruma[i] = VisualUtils.Particula(PosicaoAleatoria(), cor, raio * 0.37f);
            }
            VisualUtils.Preencher(bruma, pBruma);

            // ---- 2. Pó (pequeno e brilhante, modo aditivo) ----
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

        /// <summary>
        /// Posição aleatória dentro da nuvem: distribuição normal em cada
        /// eixo (desvio de 45% do raio em X/Z e menos em Y, pelo achatamento).
        /// </summary>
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
