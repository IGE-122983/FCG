using System.Collections.Generic;
using UnityEngine;

namespace SistemaPlanetario.Fase2
{
    public class AnimadorOrbitalFase2 : MonoBehaviour
    {
        public const float VelocidadeMinima = 1f;
        public const float VelocidadeMaxima = 10000f;

        [Header("Velocidade da animação")]
        [Range(VelocidadeMinima, VelocidadeMaxima)]
        [SerializeField] private float multiplicadorVelocidade = 1f;

        public float MultiplicadorVelocidade
        {
            get => multiplicadorVelocidade;
            set => multiplicadorVelocidade = Mathf.Clamp(value, VelocidadeMinima, VelocidadeMaxima);
        }

        private readonly Dictionary<Transform, float> faseAtualPorCorpo = new Dictionary<Transform, float>();

        public void RegistarPasso(InterpretadorFase2.PassoCena passo, InterpretadorFase2.PassoCena passoAnterior = null)
        {
            faseAtualPorCorpo.Clear();
            if (passo == null) return;

            Dictionary<string, float> fasesPorChave = new Dictionary<string, float>();
            if (passoAnterior != null)
            {
                int indicePlanetaAnt = 0;
                foreach (var infoAnt in passoAnterior.corposComMassa)
                {
                    if (infoAnt == null) continue;
                    var animAnt = infoAnt.GetComponent<CorpoOrbitalFase2>();
                    if (animAnt != null)
                    {
                        string chave = ObterChaveLinhagem(infoAnt.simbolo, ref indicePlanetaAnt);
                        if (!string.IsNullOrEmpty(chave))
                            fasesPorChave[chave] = animAnt.AnguloOrbitalRad;
                    }
                }
            }

            int indicePlanetaAtual = 0;
            foreach (var info in passo.corposComMassa)
            {
                if (info == null) continue;

                var anim = info.GetComponent<CorpoOrbitalFase2>();
                if (anim == null)
                    anim = info.gameObject.AddComponent<CorpoOrbitalFase2>();

                float faseInicial = info.faseInicialRad;
                string chave = ObterChaveLinhagem(info.simbolo, ref indicePlanetaAtual);

                if (!string.IsNullOrEmpty(chave) && fasesPorChave.TryGetValue(chave, out float faseHerdada))
                    faseInicial = faseHerdada;

                anim.Configurar(info, faseInicial);
                faseAtualPorCorpo[info.transform] = anim.AnguloOrbitalRad;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime * multiplicadorVelocidade;
            if (dt <= 0f) return;

            List<Transform> chaves = new List<Transform>(faseAtualPorCorpo.Keys);
            foreach (Transform t in chaves)
            {
                if (t == null) continue;
                var anim = t.GetComponent<CorpoOrbitalFase2>();
                if (anim != null)
                {
                    anim.Avancar(dt);
                    faseAtualPorCorpo[t] = anim.AnguloOrbitalRad;
                }
            }
        }

        private static string ObterChaveLinhagem(string simbolo, ref int indicePlaneta)
        {
            if (simbolo == "Pc" || simbolo == "Pb" || simbolo == "Pa")
            {
                string chave = $"PLANETA_{indicePlaneta}";
                indicePlaneta++;
                return chave;
            }
            return null;
        }
    }

    public class CorpoOrbitalFase2 : MonoBehaviour
    {
        private InterpretadorFase2.CorpoEstelarInfo info;
        private float anguloOrbitalRad;

        public float AnguloOrbitalRad => anguloOrbitalRad;

        public void Configurar(InterpretadorFase2.CorpoEstelarInfo dados, float faseInicialRad)
        {
            info = dados;
            anguloOrbitalRad = faseInicialRad;
            AtualizarPosicaoOrbital();
        }

        public void Avancar(float deltaSegundosEscalado)
        {
            if (info == null) return;

            if (info.raioOrbita > 0f && Mathf.Abs(info.velocidadeOrbitaRadPorSeg) > 0f)
            {
                anguloOrbitalRad += info.velocidadeOrbitaRadPorSeg * deltaSegundosEscalado;
                AtualizarPosicaoOrbital();
            }

            if (Mathf.Abs(info.velocidadeRotacaoRadPorSeg) > 0f)
            {
                float anguloRotacaoDeg = info.velocidadeRotacaoRadPorSeg * deltaSegundosEscalado * Mathf.Rad2Deg;
                Vector3 eixo = info.eixoRotacaoLocal.sqrMagnitude > 0.0001f
                    ? info.eixoRotacaoLocal.normalized
                    : Vector3.up;
                transform.Rotate(eixo, anguloRotacaoDeg, Space.Self);
            }
        }

        private void AtualizarPosicaoOrbital()
        {
            if (info == null) return;
            transform.localPosition = new Vector3(
                Mathf.Cos(anguloOrbitalRad) * info.raioOrbita,
                0f,
                Mathf.Sin(anguloOrbitalRad) * info.raioOrbita
            );
        }
    }
}