using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SistemaPlanetario
{
    // Gere a alternância entre a Fase 1 e a Fase 2 (objetos de simulação, Canvas e HUD).
    public class GestorFases : MonoBehaviour
    {
        [Header("Objetos Principais (Motor + Cena)")]
        [SerializeField] private GameObject fase1Objeto;
        [SerializeField] private GameObject fase2Objeto;
        [SerializeField] private GameObject naveEspacialObjeto; // Escondida durante a Fase 1

        [Header("Interfaces (Canvas de cada Fase)")]
        [SerializeField] private GameObject canvasFase1;
        [SerializeField] private GameObject canvasFase2;
        [SerializeField] private GameObject hudNaveObjeto;      // Escondido durante a Fase 1

        [Header("Botão de Troca de Modo")]
        [SerializeField] private Button botaoTrocarFase;
        [SerializeField] private TMP_Text textoBotaoFase;

        [Header("Arranque")]
        [SerializeField] private bool comecarNaFase2 = true;

        private bool emFase2;

        private void Start()
        {
            if (botaoTrocarFase != null)
                botaoTrocarFase.onClick.AddListener(AlternarFase);

            AtivarFase(comecarNaFase2);
        }

        private void OnDestroy()
        {
            if (botaoTrocarFase != null)
                botaoTrocarFase.onClick.RemoveListener(AlternarFase);
        }

        public void AlternarFase()
        {
            AtivarFase(!emFase2);
        }

        public void AtivarFase(bool ativarFase2)
        {
            emFase2 = ativarFase2;

            if (fase1Objeto != null) fase1Objeto.SetActive(!emFase2);
            if (canvasFase1 != null) canvasFase1.SetActive(!emFase2);

            if (fase2Objeto != null) fase2Objeto.SetActive(emFase2);
            if (canvasFase2 != null) canvasFase2.SetActive(emFase2);
            if (naveEspacialObjeto != null) naveEspacialObjeto.SetActive(emFase2);
            if (hudNaveObjeto != null) hudNaveObjeto.SetActive(emFase2);

            if (textoBotaoFase != null)
                textoBotaoFase.text = emFase2 ? "Modo: Fase 2  (Mudar p/ Fase 1)" : "Modo: Fase 1  (Mudar p/ Fase 2)";
        }
    }
}
