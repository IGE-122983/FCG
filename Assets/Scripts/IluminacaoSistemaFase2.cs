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
    //    4. Em cada passo, ajusta a intensidade da luz da estrela às distâncias
    //       dos corpos: a luz pontual cai com 1/d², por isso sem este ajuste os
    //       planetas de fora ficavam às escuras. A intensidade é escolhida a
    //       meio caminho (média geométrica) entre o corpo mais próximo e o mais
    //       afastado: os de dentro não ficam "queimados" (brancos) e os de fora
    //       continuam com o lado de dia visível.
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
            if (estrela == null) return;   // proto-estrela: tem a sua própria luz fraca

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

            // Ainda sem planetas: usa uma distância por defeito
            if (maisAfastado <= 0f)
            {
                maisPerto = distanciaPorDefeito;
                maisAfastado = distanciaPorDefeito;
            }
            maisPerto = Mathf.Max(distanciaMinimaCorpo, maisPerto);
            maisAfastado = Mathf.Max(maisPerto, maisAfastado);

            // Iluminância a uma distância d = intensidade / d².
            // Com intensidade = E · dPerto · dLonge, a iluminância no corpo mais próximo
            // é E·dLonge/dPerto e no mais afastado é E·dPerto/dLonge (simétrico em escala log).
            float intensidade = iluminanciaMedia * maisPerto * maisAfastado;
            float alcance = maisAfastado * 2.5f;   // bem maior do que o sistema: o corte suave do URP não se nota

            estrela.AjustarLuz(intensidade, alcance);
        }
    }
}
