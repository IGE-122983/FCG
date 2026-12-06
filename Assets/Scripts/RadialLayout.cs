using UnityEngine;

// Distribui os elementos filhos de UI ao longo de um arco circular.
public class RadialLayout : MonoBehaviour
{
    [Header("Configuração do Arco")]
    public float radius = 200f;
    [Range(0f, 360f)] public int startAngle = -90;
    [Range(0f, 360f)] public int endAngle = 90;

    void Start()
    {
        CalculateLayout();
    }

    void OnValidate()
    {
        if (!Application.isPlaying)
        {
            CalculateLayout();
        }
    }

    public void CalculateLayout()
    {
        int childCount = transform.childCount;
        if (childCount == 0) return;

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

                rect.anchoredPosition = new Vector2(x, y);
                currentAngle += angleStep;
            }
        }
    }
}
