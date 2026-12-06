using System;
using System.Collections.Generic;
using UnityEngine;

// Representa um símbolo do L-System determinístico da Fase 1.
[Serializable]
public class SimboloLSystem
{
    public string id;
    public Dictionary<string, float> parametros = new Dictionary<string, float>();

    public SimboloLSystem(string id)
    {
        this.id = id;
    }

    public SimboloLSystem Clonar()
    {
        var copia = new SimboloLSystem(id);
        foreach (var kv in parametros)
            copia.parametros[kv.Key] = kv.Value;
        return copia;
    }

    public override string ToString()
    {
        return id;
    }
}

// Regra de produção do L-System determinístico (predecessor -> sucessor).
public class ProducaoLSystem
{
    public string predecessor;
    public Func<SimboloLSystem, bool> condicao;
    public string sucessor;

    public ProducaoLSystem(string predecessor, string sucessor, Func<SimboloLSystem, bool> condicao = null)
    {
        this.predecessor = predecessor;
        this.sucessor = sucessor;
        this.condicao = condicao;
    }

    public bool PodeAplicar(SimboloLSystem simbolo)
    {
        if (simbolo == null || simbolo.id != predecessor)
            return false;

        return condicao == null || condicao(simbolo);
    }
}

// Motor de reescrita e histórico de passos do L-System determinístico da Fase 1.
public class LSystem
{
    private string axiom;
    private readonly List<ProducaoLSystem> producoes = new List<ProducaoLSystem>();
    private readonly List<string> history = new List<string>();
    private int currentStep = 0;

    public string Axiom => axiom;
    public int CurrentStep => currentStep;
    public IReadOnlyList<string> History => history;
    public string PalavraAtual => history.Count > 0 ? history[currentStep] : string.Empty;
    public bool Terminou { get; private set; }

    public void CarregarFicheiro(TextAsset systemFile)
    {
        producoes.Clear();
        history.Clear();
        currentStep = 0;
        Terminou = false;
        axiom = null;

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
                    StringSplitOptions.None
                );

                if (parts.Length == 2)
                {
                    string predecessor = parts[0].Trim();
                    string successor = parts[1].Trim();
                    producoes.Add(new ProducaoLSystem(predecessor, successor));
                }
            }
        }

        Debug.Log("Axioma carregado: " + axiom);
        Debug.Log("Regras carregadas: " + producoes.Count);

        if (!string.IsNullOrEmpty(axiom))
        {
            history.Add(axiom);
            Debug.Log("Passo 0: " + history[0]);
        }
    }

    public void Reiniciar()
    {
        currentStep = 0;
        Terminou = false;

        if (history.Count > 0)
        {
            string inicial = history[0];
            history.Clear();
            history.Add(inicial);
            Debug.Log("Sistema reiniciado!");
            Debug.Log("Passo 0: " + history[0]);
        }
    }

    public string Rewrite(string current, int n)
    {
        if (n <= 0)
            return current;

        return Rewrite(DerivarUmaVez(current), n - 1);
    }

    public bool AvancarPasso()
    {
        if (Terminou || history.Count == 0)
            return false;

        if (currentStep + 1 < history.Count)
        {
            currentStep++;
            Debug.Log("Passo " + currentStep + ": " + history[currentStep]);
            return true;
        }

        string nextWord = DerivarUmaVez(history[currentStep]);

        // Fim detetado quando a derivação não altera a palavra
        if (nextWord == history[currentStep])
        {
            Terminou = true;
            Debug.Log("Evolução terminada no passo " + currentStep);
            return false;
        }

        history.Add(nextWord);
        currentStep++;

        // Se o novo passo já não tem alterações possíveis ao derivar, sinaliza o fim
        if (DerivarUmaVez(nextWord) == nextWord)
            Terminou = true;

        Debug.Log("Passo " + currentStep + ": " + history[currentStep]);
        return true;
    }

    public bool RecuarPasso()
    {
        if (currentStep <= 0)
            return false;

        currentStep--;
        Terminou = false;
        Debug.Log("Passo " + currentStep + ": " + history[currentStep]);
        return true;
    }

    private List<SimboloLSystem> ParsePalavra(string word)
    {
        var lista = new List<SimboloLSystem>();
        string[] symbols = word.Split(
            new char[] { ' ' },
            StringSplitOptions.RemoveEmptyEntries
        );

        foreach (string symbol in symbols)
            lista.Add(new SimboloLSystem(symbol));

        return lista;
    }

    // Reescrita de 1 passo sobre a sequência de símbolos
    private string DerivarUmaVez(string current)
    {
        List<SimboloLSystem> simbolos = ParsePalavra(current);
        var resultado = new List<string>();

        foreach (SimboloLSystem simbolo in simbolos)
        {
            ProducaoLSystem aplicavel = null;
            foreach (var prod in producoes)
            {
                if (prod.PodeAplicar(simbolo))
                {
                    aplicavel = prod;
                    break;
                }
            }

            if (aplicavel != null)
                resultado.Add(aplicavel.sucessor);
            else
                resultado.Add(simbolo.id);
        }

        return string.Join(" ", resultado);
    }
}
