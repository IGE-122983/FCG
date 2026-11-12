using UnityEngine;
using UnityEngine.UI;
using TMPro; // Não te esqueças de importar o TextMeshPro

public class SliderValueDisplay : MonoBehaviour
{
    public Slider mySlider;          // Arrasta o teu Slider para aqui
    public TextMeshProUGUI valueText; // Arrasta o teu TextMeshPro para aqui

    void Update()
    {
        if (mySlider != null && valueText != null)
        {
            // Mostra o valor atual arredondado para número inteiro
            valueText.text = Mathf.RoundToInt(mySlider.value).ToString();
        }
    }
}