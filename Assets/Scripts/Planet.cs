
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

    [Header("Transições")]
    [Tooltip("Anima a passagem entre passos em vez de apagar e desenhar tudo de novo.")]
    [SerializeField] private bool animarTransicoes = true;
    [Tooltip("Duração de cada transição, em segundos.")]
    [SerializeField] private float duracaoTransicao = 2f;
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

            // Espera pelo fim da animação antes de avançar outra vez
            float espera = animarTransicoes ? Mathf.Max(playInterval, duracaoTransicao) : playInterval;
            yield return new WaitForSeconds(espera);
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

        // Para trás: constrói o passo anterior e faz a mesma animação ao contrário
        MudarDePasso(false);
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
        MudarDePasso(true);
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

    // =================================================================
    //  Desenho dos passos
    // =================================================================

    // Cada passo desenhado fica num objeto "contentor" próprio. Assim,
    // durante uma transição, o passo antigo e o novo podem existir ao
    // mesmo tempo e transformar-se um no outro.
    private class Passo
    {
        public Transform raiz;
        public List<Elemento> elementos = new List<Elemento>();   // um por símbolo da palavra, pela ordem
    }

    // Um símbolo da palavra (ex.: "d2", "M", "P[l][l]") e o objeto que o desenha
    private class Elemento
    {
        public string token;     // símbolo completo, tal como está na palavra
        public string simbolo;   // símbolo principal: n, p, e, d3, d2, d1, D, M, N, P
        public GameObject go;
    }

    private Passo passoVisivel;

    // Estado da transição em curso
    private Coroutine transicao;
    private Passo transDe, transPara;    // passo k e passo k+1
    private bool transFrente;            // true = k -> k+1, false = k+1 -> k
    private List<int>[] transFilhos;     // para cada elemento de transDe, os índices dos filhos em transPara

    // Desenhar a etapa atual de uma vez, sem animação (início, Reset, slider do raio)
    private void DrawCurrentStep()
    {
        TerminarTransicao();

        // Apagar objetos das etapas anteriores
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        passoVisivel = ConstruirPasso(history[currentStep]);
    }

    // Avançar/recuar um passo. Com as transições ligadas, o passo antigo
    // transforma-se no novo; senão, faz como antes (apaga e desenha).
    private void MudarDePasso(bool paraAFrente)
    {
        if (!animarTransicoes || passoVisivel == null || duracaoTransicao <= 0f)
        {
            DrawCurrentStep();
            return;
        }

        // Se ainda houver uma transição a meio, acaba-a já
        TerminarTransicao();

        Passo novo = ConstruirPasso(history[currentStep]);

        // As regras dizem sempre como o passo k vira o passo k+1.
        // A andar para trás, o passo novo é o k e o que está visível é o k+1.
        transDe = paraAFrente ? passoVisivel : novo;
        transPara = paraAFrente ? novo : passoVisivel;
        transFrente = paraAFrente;
        transFilhos = Linhagem(transDe, transPara);

        PrepararTransicao();
        AplicarTransicao(paraAFrente ? 0f : 1f);   // primeiro frame já no estado certo
        transicao = StartCoroutine(Transicao());
    }

    // =================================================================
    //  Interpretar a palavra e criar objetos 3D
    // =================================================================
    private Passo ConstruirPasso(string word)
    {
        Passo passo = new Passo();
        passo.raiz = new GameObject("Passo " + currentStep).transform;
        passo.raiz.SetParent(transform, false);

        int indiceOrbita = 0;
        Transform ultimoCorpo = null;

        Stack<Transform> pilha = new Stack<Transform>();

        Dictionary<Transform, int> luasPorCorpo =
            new Dictionary<Transform, int>();

        // Cada símbolo da palavra está separado por espaços (ex.: "e P[l][l] N M").
        // Dentro de um símbolo podem existir ramos [ ] com luas.
        string[] tokens = word.Split(
            new char[] { ' ' },
            System.StringSplitOptions.RemoveEmptyEntries
        );

        foreach (string token in tokens)
        {
            // Separar o token em símbolos, incluindo [ e ] (d3, d2 e d1 contam como um só)
            List<string> simbolos = new List<string>();

            for (int i = 0; i < token.Length; i++)
            {
                char c = token[i];

                if (c == 'd' && i + 1 < token.Length && char.IsDigit(token[i + 1]))
                {
                    simbolos.Add(token.Substring(i, 2));
                    i++;
                }
                else
                {
                    simbolos.Add(c.ToString());
                }
            }

            Elemento elemento = null;

            // Interpretar os símbolos
            foreach (string s in simbolos)
            {
                if (s == "[")
                {
                    if (ultimoCorpo != null)
                        pilha.Push(ultimoCorpo);
                    continue;
                }

                if (s == "]")
                {
                    if (pilha.Count > 0)
                        ultimoCorpo = pilha.Pop();
                    continue;
                }

                // Semente fixa por símbolo e órbita: o mesmo elemento sai sempre
                // igual (a mesma nuvem, o mesmo planeta), em vez de ser sorteado
                // de novo a cada passo.
                int numeroDaLua = 0;
                if (s == "l" && pilha.Count > 0 && luasPorCorpo.ContainsKey(pilha.Peek()))
                    numeroDaLua = luasPorCorpo[pilha.Peek()];
                Random.InitState(Semente(s, indiceOrbita, numeroDaLua));

                GameObject go = new GameObject(s);
                go.transform.SetParent(passo.raiz, false);
                bool principal = true;   // false para as luas (pertencem ao corpo do token)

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
                    case "N":
                    case "P":
                        indiceOrbita++;

                        if (s == "M") go.AddComponent<Planetesimal>().Configurar(0.25f);
                        if (s == "N") go.AddComponent<ProtoPlaneta>().Configurar(0.45f);
                        if (s == "P") go.AddComponent<SistemaPlanetario.Visuais.Planeta>().Configurar(0.7f);

                        // Os corpos ficam no contentor do passo (centro = posição da
                        // estrela) e não dentro da estrela: a estrela tem escala 0.55,
                        // o que encolhia as órbitas e os corpos e os tirava de cima
                        // dos anéis onde se formaram.
                        Orbita orbita = go.AddComponent<Orbita>();
                        orbita.raio = radius * indiceOrbita;
                        orbita.velocidade = 40f / Mathf.Pow(indiceOrbita, 1.5f);
                        orbita.faseInicial = indiceOrbita * 97f;

                        ultimoCorpo = go.transform;
                        break;

                    case "l":
                        principal = false;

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
                        principal = false;
                        Destroy(go);
                        break;
                }

                // O primeiro objeto do token é o que representa o símbolo nas transições
                if (principal && elemento == null)
                {
                    go.AddComponent<Transicionavel>().Registar();
                    elemento = new Elemento { token = token, simbolo = s, go = go };
                }
            }

            // Guardar sempre um elemento por token, para a ordem bater certo com a palavra
            passo.elementos.Add(elemento ?? new Elemento { token = token, simbolo = token, go = null });
        }

        return passo;
    }

    // Semente determinística a partir do símbolo e da posição na palavra
    private static int Semente(string simbolo, int orbita, int lua)
    {
        int h = 17;
        foreach (char c in simbolo) h = h * 31 + c;
        h = h * 31 + orbita;
        h = h * 31 + lua;
        return h;
    }

    // =================================================================
    //  Transições entre passos
    // =================================================================

    // Para cada símbolo do passo k, que símbolos do passo k+1 nasceram dele.
    // Ex.: "p d3" -> "e D d2": p deu [e], d3 deu [D, d2].
    private List<int>[] Linhagem(Passo de, Passo para)
    {
        var filhos = new List<int>[de.elementos.Count];
        int j = 0;

        for (int i = 0; i < de.elementos.Count; i++)
        {
            string token = de.elementos[i].token;
            int n = 1;

            if (rules.ContainsKey(token))
                n = rules[token].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length;

            filhos[i] = new List<int>();
            for (int f = 0; f < n && j < para.elementos.Count; f++, j++)
                filhos[i].Add(j);
        }

        return filhos;
    }

    // Um símbolo que não mudou (ex.: e -> e, P[l][l] -> P[l][l])
    private bool Igual(int i)
    {
        return transFilhos[i].Count == 1 &&
               transPara.elementos[transFilhos[i][0]].token == transDe.elementos[i].token;
    }

    // Antes de animar: os corpos novos continuam na órbita onde estavam os antigos
    private void PrepararTransicao()
    {
        for (int i = 0; i < transDe.elementos.Count; i++)
        {
            if (transFilhos[i].Count == 0) continue;

            GameObject goDe = transDe.elementos[i].go;
            GameObject goPara = transPara.elementos[transFilhos[i][0]].go;
            if (goDe == null || goPara == null) continue;

            GameObject goVisivel = transFrente ? goDe : goPara;
            GameObject goNovo = transFrente ? goPara : goDe;

            // Continuidade das órbitas (corpo e luas)
            CopiarOrbitas(goVisivel, goNovo);

            // Símbolo igual: mostra-se só o objeto novo, que é idêntico (mesma semente)
            if (Igual(i))
                goVisivel.SetActive(false);
        }
    }

    // Copia o ângulo de cada órbita (corpo e luas, pela mesma ordem) de um objeto para outro
    private static void CopiarOrbitas(GameObject de, GameObject para)
    {
        Orbita[] a = de.GetComponentsInChildren<Orbita>(true);
        Orbita[] b = para.GetComponentsInChildren<Orbita>(true);

        for (int i = 0; i < a.Length && i < b.Length; i++)
            b[i].Angulo = a[i].Angulo;
    }

    private IEnumerator Transicao()
    {
        float tempo = 0f;

        while (tempo < duracaoTransicao)
        {
            tempo += Time.deltaTime;
            float t = Mathf.Clamp01(tempo / duracaoTransicao);

            // Para trás, a mesma animação corre do fim para o início
            AplicarTransicao(transFrente ? t : 1f - t);
            yield return null;
        }

        transicao = null;
        TerminarTransicao();
    }

    // Acaba a transição em curso: fica só o passo de chegada, no estado normal
    private void TerminarTransicao()
    {
        if (transDe == null) return;

        if (transicao != null)
        {
            StopCoroutine(transicao);
            transicao = null;
        }

        Passo chegada = transFrente ? transPara : transDe;
        Passo saida = transFrente ? transDe : transPara;

        if (saida.raiz != null)
            Destroy(saida.raiz.gameObject);

        foreach (Elemento e in chegada.elementos)
        {
            if (e.go == null) continue;
            e.go.SetActive(true);
            e.go.GetComponent<Transicionavel>().Repor();

            Anel anel = e.go.GetComponent<Anel>();
            if (anel != null) { anel.formacao = 1f; anel.agrupar = 0f; }
        }

        passoVisivel = chegada;
        transDe = null;
        transPara = null;
        transFilhos = null;
    }

    // Suavização (começa e acaba devagar)
    private static float Suave(float t)
    {
        return t * t * (3f - 2f * t);
    }

    // Parte de t entre a e b, convertida para 0..1 (para escalonar efeitos)
    private static float Troco(float t, float a, float b)
    {
        return Mathf.Clamp01((t - a) / (b - a));
    }

    // Aplica o estado da animação para t entre 0 (passo k) e 1 (passo k+1)
    private void AplicarTransicao(float t)
    {
        for (int i = 0; i < transDe.elementos.Count; i++)
        {
            Elemento de = transDe.elementos[i];
            if (de.go == null || transFilhos[i].Count == 0 || Igual(i)) continue;

            Elemento f0 = transPara.elementos[transFilhos[i][0]];
            Elemento f1 = transFilhos[i].Count > 1 ? transPara.elementos[transFilhos[i][1]] : null;

            Transicionavel a = de.go.GetComponent<Transicionavel>();

            switch (de.simbolo)
            {
                // n -> p d3 : a nebulosa colapsa; o centro acende a proto-estrela
                // e o resto achata-se no disco quente
                case "n":
                {
                    float e = Suave(t);
                    a.Escala(new Vector3(1f - 0.75f * e, 1f - 0.9f * e, 1f - 0.75f * e));
                    a.Alfa(1f - Troco(t, 0.5f, 1f));

                    Transicionavel proto = f0.go.GetComponent<Transicionavel>();
                    proto.Escala(Suave(Troco(t, 0.35f, 0.9f)));
                    proto.Alfa(Troco(t, 0.35f, 0.6f));

                    if (f1 != null && f1.go != null)
                    {
                        Transicionavel disco = f1.go.GetComponent<Transicionavel>();
                        disco.Escala(Mathf.Lerp(1.3f, 1f, Suave(Troco(t, 0.3f, 1f))));
                        disco.Alfa(Troco(t, 0.5f, 1f));
                    }
                    break;
                }

                // p -> e : a proto-estrela incha e apaga-se por dentro da estrela,
                // que cresce, fica branca e dá um clarão
                case "p":
                {
                    float escalaProto = Mathf.Lerp(1f, 1.3f, Suave(Troco(t, 0f, 0.5f)))
                                        * (1f - Suave(Troco(t, 0.55f, 0.85f)));
                    a.Escala(escalaProto);
                    a.Alfa(1f - Troco(t, 0.3f, 0.8f));

                    Transicionavel estrela = f0.go.GetComponent<Transicionavel>();
                    estrela.Escala(Mathf.Lerp(0.3f, 1f, Suave(Troco(t, 0.3f, 0.8f))));
                    estrela.Alfa(Troco(t, 0.3f, 0.6f));
                    estrela.Brilho(1f + 2f * Mathf.Sin(Mathf.PI * Troco(t, 0.4f, 0.9f)));
                    break;
                }

                // dk -> D dk-1 (ou d1 -> D) : o disco condensa num anel de rochas
                // e o que sobra do gás encolhe para o disco seguinte
                case "d3":
                case "d2":
                case "d1":
                {
                    a.Alfa(1f - Troco(t, 0.2f, 0.8f));

                    Anel anel = f0.go.GetComponent<Anel>();
                    if (anel != null) anel.formacao = Suave(Troco(t, 0.25f, 1f));

                    if (f1 != null && f1.go != null)
                    {
                        Disco dVelho = de.go.GetComponent<Disco>();
                        Disco dNovo = f1.go.GetComponent<Disco>();
                        float razao = (dNovo.raioInterior + dNovo.raioExterior) /
                                      (dVelho.raioInterior + dVelho.raioExterior);

                        a.Escala(Mathf.Lerp(1f, razao, Suave(t)));

                        Transicionavel novo = f1.go.GetComponent<Transicionavel>();
                        novo.Escala(Mathf.Lerp(1f / razao, 1f, Suave(t)));
                        novo.Alfa(Troco(t, 0.3f, 0.9f));
                    }
                    break;
                }

                // D -> M : as rochas do anel juntam-se ao longo da órbita
                // até ao ponto onde nasce o planetesimal
                case "D":
                {
                    Anel anel = de.go.GetComponent<Anel>();
                    Vector3 local = anel.transform.InverseTransformPoint(f0.go.transform.position);
                    anel.anguloAlvo = Mathf.Atan2(local.z, local.x) * Mathf.Rad2Deg;
                    anel.agrupar = Suave(Troco(t, 0f, 0.85f));

                    f0.go.GetComponent<Transicionavel>().Escala(Suave(Troco(t, 0.45f, 1f)));
                    break;
                }

                // M -> N : o planetesimal cresce e aquece até virar bola de magma
                case "M":
                {
                    a.Escala(1f - Suave(Troco(t, 0.4f, 0.8f)));

                    Transicionavel novo = f0.go.GetComponent<Transicionavel>();
                    novo.Escala(Suave(Troco(t, 0.2f, 0.8f)));
                    novo.Alfa(Troco(t, 0.3f, 1f));
                    break;
                }

                // N -> P[l][l] : o magma arrefece em planeta e as luas afastam-se dele
                case "N":
                {
                    a.Escala(1f - Suave(Troco(t, 0.4f, 0.8f)));
                    a.Alfa(1f - Troco(t, 0f, 0.6f));

                    // As luas são filhas do planeta: crescem e afastam-se com ele
                    f0.go.GetComponent<Transicionavel>().Escala(Suave(Troco(t, 0.2f, 0.85f)));
                    break;
                }
            }
        }
    }
}
