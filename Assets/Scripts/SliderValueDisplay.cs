using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Atualiza um campo de texto TextMeshPro com o valor inteiro arredondado de um Slider.
public class SliderValueDisplay : MonoBehaviour
{
    public Slider mySlider;
    public TextMeshProUGUI valueText;

    void Update()
    {
        if (mySlider != null && valueText != null)
        {
            valueText.text = Mathf.RoundToInt(mySlider.value).ToString();
        }
    }
}
