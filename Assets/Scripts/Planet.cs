
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using SistemaPlanetario.Visuais;
using UnityEngine.UI;


public class Planet : MonoBehaviour
{
    [Header("L-System")]
    [SerializeField] private TextAsset systemFile;
    [SerializeField] private int age = 7;

    [Header("Planet Settings")]
    [SerializeField] private Slider radiusSlider;
    private float radius = 3f;
    [SerializeField] private float playInterval = 2f;
    [SerializeField] private TMPro.TMP_Text stepText;
    [SerializeField] private TMPro.TMP_Text statusText;
    [SerializeField] private TMPro.TMP_Text currentWordText;
    
    private bool isPlaying = false;
    private Coroutine playCoroutine;

    private string axiom;
//Regras de derivação
    private Dictionary<string, string> rules =
        new Dictionary<string, string>();

    private List<string> history = new List<string>();

    private int currentStep = 0;

    // Inicialização
    void Start()
    {
        ReadFile();

        if (string.IsNullOrEmpty(axiom))
        {
            Debug.LogError("Não foi possível carregar o axioma!");
            return;
        }

        history.Clear();
        history.Add(axiom);

        if (radiusSlider != null)
        {
            radius = radiusSlider.value;
        }

        currentStep = 0;
        UpdateEvolutionInfo();

        Debug.Log("Passo 0: " + history[0]);

        DrawCurrentStep();
    }

    // Leitura do ficheiro TXT
    private void ReadFile()
    {
        rules.Clear();

        if (systemFile == null)
        {
            Debug.LogError("Ficheiro TXT não atribuído!");
            return;
        }

        string[] lines = systemFile.text.Split('\n');

        foreach (string line in lines)
        {
            string cleanLine = line.Trim();

            if (string.IsNullOrEmpty(cleanLine))
                continue;

            if (cleanLine.StartsWith("axiom:"))
            {
                axiom = cleanLine.Substring(6).Trim();
            }
            else if (cleanLine.Contains("->"))
            {
                string[] parts = cleanLine.Split(
                    new string[] { "->" },
                    System.StringSplitOptions.None
                );

                if (parts.Length == 2)
                {
                    string predecessor = parts[0].Trim();
                    string successor = parts[1].Trim();

                    rules[predecessor] = successor;
                }
            }
        }

        Debug.Log("Axioma carregado: " + axiom);
        Debug.Log("Regras carregadas: " + rules.Count);
    }

    private void UpdateEvolutionInfo()
{
    // Atualizar o passo
    if (stepText != null)
    {
        stepText.text = $"{currentStep} / {age}";
    }

    // Atualizar o estado da evolução
    if (statusText != null)
    {
        statusText.text = currentStep >= age
            ? "Finished"
            : "Unfinished";
    }

    // Atualizar a palavra atual
    if (currentWordText != null && history.Count > 0)
    {
        currentWordText.text = history[currentStep];
    }
}


    private void OnEnable()
    {
        if (radiusSlider != null)
            radiusSlider.onValueChanged.AddListener(OnRadiusChanged);
    }

    private void OnDisable()
    {
        if (radiusSlider != null)
            radiusSlider.onValueChanged.RemoveListener(OnRadiusChanged);
    }

    private void OnRadiusChanged(float value)
    {
        radius = value;
        ResetSystem();
    }

    // Reescrita do L-System
    private string rewrite(string current, int n)
    {
        if (n <= 0)
            return current;

        string[] symbols = current.Split(
            new char[] { ' ' },
            System.StringSplitOptions.RemoveEmptyEntries
        );

        string result = "";

        foreach (string symbol in symbols)
        {
            if (rules.ContainsKey(symbol))
                result += rules[symbol];
            else
                result += symbol;

            result += " ";
        }

        return rewrite(result.Trim(), n - 1);
    }

    // Botão Play
    public void PlaySystem()
    {
        if (isPlaying)
        {
            StopCoroutine(playCoroutine);
            isPlaying = false;
            playCoroutine = null;
        }
        else
        {
            if (currentStep >= age)
                return;

            isPlaying = true;
            playCoroutine = StartCoroutine(PlayEvolution());
        }
    }

    private IEnumerator PlayEvolution()
    {
        while (currentStep < age)
        {
            int previousStep = currentStep;

            NextStep();

            // Se não avançou, termina a reprodução
            if (currentStep == previousStep)
                break;

            yield return new WaitForSeconds(playInterval);
        }

        isPlaying = false;
        playCoroutine = null;
    }

    
    public void PreviousStep()
    {
        if (currentStep <= 0)
            return;

        currentStep--;
        UpdateEvolutionInfo();
        
        Debug.Log(
            "Passo " + currentStep + ": " + history[currentStep]
        );

        DrawCurrentStep();
       
    }

    public void NextStep()
    {
        if (currentStep >= age)
            return;

        if (currentStep + 1 < history.Count)
        {
            currentStep++;
        }
        else
        {
            string nextWord = rewrite(history[currentStep], 1);

            if (nextWord == history[currentStep])
                return;

            history.Add(nextWord);
            currentStep++;
            
        }

        Debug.Log(
            "Passo " + currentStep + ": " + history[currentStep]
        );
        UpdateEvolutionInfo();
        DrawCurrentStep();
        
    }

    // Botão Reset
    public void ResetSystem()
    {
        if (isPlaying)
        {
            StopCoroutine(playCoroutine);
            isPlaying = false;
            playCoroutine = null;
        }

        currentStep = 0;  
        

        Debug.Log("Sistema reiniciado!");
        Debug.Log("Passo 0: " + history[0]);

        DrawCurrentStep();
        UpdateEvolutionInfo();
    }

    // Desenhar a etapa atual
    private void DrawCurrentStep()
    {
        loop(history[currentStep], transform, new State());
    }
// Interpretar a palavra e criar objetos 3D
    
private void loop(string word, Transform parent, State state)
{
    // Apagar objetos da etapa anterior
    for (int i = parent.childCount - 1; i >= 0; i--)
    {
        Destroy(parent.GetChild(i).gameObject);
    }

    int indiceOrbita = 0;
    Transform ultimoCorpo = null;
    Transform centroSistema = null;

    Stack<Transform> pilha = new Stack<Transform>();

    Dictionary<Transform, int> luasPorCorpo =
        new Dictionary<Transform, int>();

    // Separar todos os símbolos, incluindo [ e ]
    List<string> simbolos = new List<string>();

    for (int i = 0; i < word.Length; i++)
    {
        char c = word[i];

        if (c == '[' || c == ']')
        {
            simbolos.Add(c.ToString());
        }
        else if (c == ' ')
        {
            continue;
        }
        else if (c == 'd' && i + 1 < word.Length)
        {
            simbolos.Add(word.Substring(i, 2));
            i++;
        }
        else
        {
            simbolos.Add(c.ToString());
        }
    }

    // Interpretar os símbolos
    foreach (string s in simbolos)
    {
        Debug.Log("SÍMBOLO: " + s);

        GameObject go = new GameObject(s);
        go.transform.SetParent(parent, false);

        switch (s)
        {
            case "n":
                go.AddComponent<Nuvem>().Configurar(3.5f * radius);
                break;

            case "p":
                go.AddComponent<ProtoEstrela>().Configurar(0.7f);
                ultimoCorpo = go.transform;
                break;

            case "e":
                go.AddComponent<Estrela>().Configurar(1.1f);
                ultimoCorpo = go.transform;
                centroSistema = go.transform;
                break;

            case "d3":
            case "d2":
            case "d1":
                int k = s[1] - '0';

                go.AddComponent<Disco>().Configurar(
                    radius * (indiceOrbita + 0.5f),
                    (k + 0.5f) * radius
                );
                break;

            case "D":
                indiceOrbita++;

                go.AddComponent<Anel>().Configurar(
                    radius * indiceOrbita
                );
                break;

            case "M":
                indiceOrbita++;

                go.AddComponent<Planetesimal>().Configurar(0.25f);

                if (centroSistema != null)
                     go.transform.SetParent(centroSistema, false);


                Orbita orbitaM = go.AddComponent<Orbita>();
                orbitaM.raio = radius * indiceOrbita;
                orbitaM.velocidade = 40f / Mathf.Pow(indiceOrbita, 1.5f);
                orbitaM.faseInicial = indiceOrbita * 97f;

                ultimoCorpo = go.transform;
                break;

            case "N":
                indiceOrbita++;

                go.AddComponent<ProtoPlaneta>().Configurar(0.45f);

                if (centroSistema != null)
                    go.transform.SetParent(centroSistema, false);


                Orbita orbitaN = go.AddComponent<Orbita>();
                orbitaN.raio = radius * indiceOrbita;
                orbitaN.velocidade = 40f / Mathf.Pow(indiceOrbita, 1.5f);
                orbitaN.faseInicial = indiceOrbita * 97f;

                ultimoCorpo = go.transform;
                break;

            case "P":
                indiceOrbita++;

                go.AddComponent<SistemaPlanetario.Visuais.Planeta>()
                    .Configurar(0.7f);

                if (centroSistema != null)
                    go.transform.SetParent(centroSistema, false);


                Orbita orbitaP = go.AddComponent<Orbita>();
                orbitaP.raio = radius * indiceOrbita;
                orbitaP.velocidade = 40f / Mathf.Pow(indiceOrbita, 1.5f);
                orbitaP.faseInicial = indiceOrbita * 97f;

                ultimoCorpo = go.transform;
                break;

            case "[":
                if (ultimoCorpo != null)
                    pilha.Push(ultimoCorpo);

                Destroy(go);
                break;

            case "]":
                if (pilha.Count > 0)
                    ultimoCorpo = pilha.Pop();

                Destroy(go);
                break;

            case "l":
                if (pilha.Count > 0)
                {
                    Transform pai = pilha.Peek();

                    go.transform.SetParent(pai, false);

                    if (!luasPorCorpo.ContainsKey(pai))
                        luasPorCorpo[pai] = 0;

                    int numeroLua = luasPorCorpo[pai];

                    go.AddComponent<Lua>().Configurar(
                        0.13f,
                        1.25f,
                        numeroLua
                    );

                    luasPorCorpo[pai]++;
                }
                else
                {
                    Debug.LogWarning("Lua sem planeta associado!");
                    Destroy(go);
                }
                break;

            default:
                Destroy(go);
                break;
        }
    }
}

}
