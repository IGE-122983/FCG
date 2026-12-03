using System.Collections.Generic;
using UnityEngine;

namespace SistemaPlanetario.Fase2
{
    // Anima a órbita (beta) e a rotação própria (alfa) dos planetesimais,
    // proto-planetas, planetas e luas. Guarda o ângulo de cada corpo pela
    // sua linhagem, para a fase se manter nas transições Pc -> Pb -> Pa.
    public class AnimadorOrbitalFase2 : MonoBehaviour
    {
        public const float VelocidadeMinima = 1f;
        public const float VelocidadeMaxima = 10000f;   // x10^4 (enunciado)

        [Header("Velocidade da animação")]
        [Range(VelocidadeMinima, VelocidadeMaxima)]
        [SerializeField] private float multiplicadorVelocidade = 1f;

        public float MultiplicadorVelocidade
        {
            get => multiplicadorVelocidade;
            set => multiplicadorVelocidade = Mathf.Clamp(value, VelocidadeMinima, VelocidadeMaxima);
        }

        // Fase inicial: zero, ou sorteada com o gerador da semente da órbita
        public bool FaseInicialAleatoria { get; set; } = true;
        public int SementeOrbita { get; set; } = 12345;

        private readonly Dictionary<int, float> anguloOrbita = new Dictionary<int, float>();
        private readonly Dictionary<int, float> anguloRotacao = new Dictionary<int, float>();
        private readonly List<InterpretadorFase2.CorpoEstelarInfo> corpos = new List<InterpretadorFase2.CorpoEstelarInfo>();

        // Esquece as fases guardadas (reset, nova semente, mudança de modo da fase)
        public void Esquecer()
        {
            anguloOrbita.Clear();
            anguloRotacao.Clear();
        }

        public void RegistarPasso(InterpretadorFase2.PassoCena passo)
        {
            corpos.Clear();
            if (passo == null) return;

            foreach (var info in passo.corposComMassa)
            {
                if (info == null || info.pivotOrbita == null) continue;

                if (!anguloOrbita.ContainsKey(info.linhagem))
                    anguloOrbita[info.linhagem] = FaseInicial(info.linhagem);
                if (!anguloRotacao.ContainsKey(info.linhagem))
                    anguloRotacao[info.linhagem] = 0f;

                corpos.Add(info);
                Aplicar(info);
            }
        }

        private float FaseInicial(int linhagem)
        {
            if (!FaseInicialAleatoria) return 0f;

            // Gerador próprio por corpo: a mesma semente dá sempre as mesmas fases
            var rng = new System.Random(unchecked(SementeOrbita * 73856093 ^ linhagem * 19349663));
            return (float)(rng.NextDouble() * Mathf.PI * 2.0);
        }

        private void Update()
        {
            float dt = Time.deltaTime * multiplicadorVelocidade;

            foreach (var c in corpos)
            {
                if (c == null) continue;
                anguloOrbita[c.linhagem] += c.velocidadeOrbitaRadPorSeg * dt;
                anguloRotacao[c.linhagem] += c.velocidadeRotacaoRadPorSeg * dt;
                Aplicar(c);
            }
        }

        private void Aplicar(InterpretadorFase2.CorpoEstelarInfo c)
        {
            // Órbita em torno do eixo y do sistema de referência
            Quaternion orbita = Quaternion.AngleAxis(anguloOrbita[c.linhagem] * Mathf.Rad2Deg, Vector3.up);
            c.pivotOrbita.localRotation = orbita;

            // Rotação própria (alfa) em torno do vetor u da tartaruga, preservando a orientação inicial
            // (LookRotation(h, u) alinha os polos +Y da esfera com u) e anulando a rotação herdada do pivotOrbita
            Quaternion rotacao = Quaternion.AngleAxis(anguloRotacao[c.linhagem] * Mathf.Rad2Deg, c.eixoRotacaoLocal);
            c.transform.localRotation = Quaternion.Inverse(orbita) * rotacao * c.orientacaoInicialLocal;
        }
    }
}
