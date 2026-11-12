using UnityEngine;

public class RadialLayout : MonoBehaviour
{
    [Header("Configuração do Arco")]
    public float radius = 200f;                  // Raio da curva (distância do centro)
    [Range(0f, 360f)] public int startAngle = -90; // Ângulo inicial (ex: -90 para começar em cima)
    [Range(0f, 360f)] public int endAngle = 90;    // Ângulo final (ex: 90 para terminar em baixo, fazendo meia-lua)

    void Start()
    {
        CalculateLayout();
    }

    void OnValidate()
    {
        // Atualiza a posição no editor enquanto mexes nos números (se o jogo não estiver a correr)
        if (!Application.isPlaying)
        {
            CalculateLayout();
        }
    }

    public void CalculateLayout()
    {
        int childCount = transform.childCount;
        if (childCount == 0) return;

        // Distribui os botões ao longo do arco especificado
        float angleStep = childCount > 1 ? (endAngle - startAngle) / (float)(childCount - 1) : 0f;
        float currentAngle = startAngle;

        for (int i = 0; i < childCount; i++)
        {
            Transform child = transform.GetChild(i);
            RectTransform rect = child.GetComponent<RectTransform>();
            if (rect != null)
            {
                float rad = currentAngle * Mathf.Deg2Rad;
                float x = Mathf.Cos(rad) * radius;
                float y = Mathf.Sin(rad) * radius;

                // Define a posição exata em formato circular/arco
                rect.anchoredPosition = new Vector2(x, y);
                currentAngle += angleStep;
            }
        }
    }
}