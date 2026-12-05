using UnityEngine;
using UnityEngine.Rendering;
using SistemaPlanetario.Visuais;

namespace SistemaPlanetario.Fase2
{
    // =====================================================================
    //  IluminacaoSistemaFase2.cs  —  lado de dia e lado de noite
    //
    //  A estrela é a ÚNICA fonte de luz do sistema (Point Light no centro
    //  dela, criada em Estrela.cs). Para se ver bem o dia e a noite:
    //    1. Desliga as luzes direcionais da cena (iluminavam tudo por igual,
    //       vindas sempre da mesma direção, e escondiam o lado da noite).
    //    2. Troca a luz ambiente do skybox por uma cor plana muito escura,
    //       para o lado da noite ficar quase preto (mas não 100% preto).
    //    3. Baixa os reflexos do ambiente (senão o lado escuro "brilha").
    //    4. Em cada passo, ajusta a intensidade da luz da estrela à distância
    //       do corpo mais afastado: a luz pontual cai com 1/d², por isso sem
    //       este ajuste os planetas de fora ficavam às escuras.
    //
    //  É adicionado automaticamente pelo SimulacaoFase2 (não é preciso mexer
    //  na cena). Os valores podem ser afinados no Inspector em Play.
    // =====================================================================
    public class IluminacaoSistemaFase2 : MonoBehaviour
    {
        [Header("Luz ambiente (lado da noite)")]
        [Tooltip("Cor da luz ambiente: quanto mais escura, mais escuro fica o lado da noite.")]
        [SerializeField] private Color corAmbiente = new Color(0.035f, 0.04f, 0.06f, 1f);
        [Range(0f, 1f)]
        [Tooltip("Intensidade dos reflexos do ambiente (skybox) nas superfícies.")]
        [SerializeField] private float intensidadeReflexos = 0.1f;
        [Tooltip("Desliga as Directional Lights da cena (a estrela passa a ser a única luz).")]
        [SerializeField] private bool desligarLuzesDirecionais = true;

        [Header("Luz da estrela")]
        [Tooltip("Iluminância no corpo mais afastado (1 = bem iluminado).")]
        [SerializeField] private float iluminanciaNaBorda = 0.9f;
        [Tooltip("Distância mínima considerada (para os passos em que ainda não há planetas).")]
        [SerializeField] private float distanciaMinima = 8f;

        private void Start()
        {
            AplicarAmbiente();
        }

        /// <summary>Desliga as luzes direcionais e escurece a luz ambiente.</summary>
        public void AplicarAmbiente()
        {
            if (desligarLuzesDirecionais)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional)
                        l.enabled = false;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = corAmbiente;
            RenderSettings.reflectionIntensity = intensidadeReflexos;
        }

        /// <summary>
        /// Chamado sempre que o passo é reconstruído: ajusta a luz da estrela
        /// para chegar ao planeta / lua mais afastado.
        /// </summary>
        public void AjustarParaPasso(InterpretadorFase2.PassoCena passo)
        {
            if (passo == null || passo.raiz == null) return;

            Estrela estrela = passo.raiz.GetComponentInChildren<Estrela>(true);
            if (estrela == null) return;   // proto-estrela: tem a sua própria luz fraca

            Vector3 centro = estrela.transform.position;
            float maisAfastado = distanciaMinima;

            foreach (var corpo in passo.corposComMassa)
            {
                if (corpo == null || corpo.transform == estrela.transform) continue;
                float d = Vector3.Distance(corpo.transform.position, centro) + corpo.raio;
                if (d > maisAfastado) maisAfastado = d;
            }

            estrela.AjustarLuz(maisAfastado, iluminanciaNaBorda);
        }
    }
}
