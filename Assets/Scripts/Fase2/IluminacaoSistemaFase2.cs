using SistemaPlanetario.Visuais;
using UnityEngine;
using UnityEngine.Rendering;

namespace SistemaPlanetario.Fase2
{
    // Isola a estrela como única fonte de luz do sistema (desligando luzes direcionais e reduzindo
    // o ambiente) e ajusta a intensidade pela média geométrica das distâncias para manter dia/noite
    // visíveis tanto nos planetas interiores como nos exteriores. Adicionado pelo SimulacaoFase2.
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
        [Tooltip("Iluminância a meio do sistema (1 = bem iluminado). Subir se os planetas estiverem escuros, descer se estiverem brancos.")]
        [SerializeField] private float iluminanciaMedia = 1.2f;
        [Tooltip("Distância usada quando ainda não há planetas (só a estrela e anéis).")]
        [SerializeField] private float distanciaPorDefeito = 8f;
        [Tooltip("Nunca considerar um corpo mais perto do que isto (evita luz fraca demais).")]
        [SerializeField] private float distanciaMinimaCorpo = 2f;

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
            if (estrela == null) return; // Proto-estrela usa a sua própria luz fraca

            Vector3 centro = estrela.transform.position;
            float maisPerto = float.MaxValue;
            float maisAfastado = 0f;

            foreach (var corpo in passo.corposComMassa)
            {
                if (corpo == null || corpo.transform == estrela.transform) continue;
                float d = Vector3.Distance(corpo.transform.position, centro);
                maisPerto = Mathf.Min(maisPerto, d);
                maisAfastado = Mathf.Max(maisAfastado, d + corpo.raio);
            }

            if (maisAfastado <= 0f)
            {
                maisPerto = distanciaPorDefeito;
                maisAfastado = distanciaPorDefeito;
            }
            maisPerto = Mathf.Max(distanciaMinimaCorpo, maisPerto);
            maisAfastado = Mathf.Max(maisPerto, maisAfastado);

            // A atenuação pontual no URP cai com 1/d²; usar dPerto * dLonge equilibra a iluminância em escala logarítmica
            float intensidade = iluminanciaMedia * maisPerto * maisAfastado;
            float alcance = maisAfastado * 2.5f;

            estrela.AjustarLuz(intensidade, alcance);
        }
    }
}
