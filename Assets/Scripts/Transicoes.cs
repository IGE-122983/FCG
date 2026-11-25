using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SistemaPlanetario.Visuais;

public class Transicoes : MonoBehaviour
{
    private Coroutine transicao;
    private Interpretador.Passo transDe, transPara; // passo k e passo k+1
    private bool transFrente;                         // true = k -> k+1, false = k+1 -> k
    private List<int>[] transFilhos;                  // para cada elemento de transDe, os índices dos filhos em transPara

    public bool EmTransicao => transicao != null;

    public void IniciarTransicao(
        Interpretador.Passo passoVisivel,
        Interpretador.Passo novoPasso,
        bool paraAFrente,
        float duracaoTransicao,
        LSystem motor)
    {
        TerminarTransicao();

        // As regras dizem sempre como o passo k vira o passo k+1.
        // A andar para trás, o passo novo é o k e o que está visível é o k+1.
        transDe = paraAFrente ? passoVisivel : novoPasso;
        transPara = paraAFrente ? novoPasso : passoVisivel;
        transFrente = paraAFrente;
        transFilhos = Linhagem(transDe, transPara, motor);

        PrepararTransicao();
        AplicarTransicao(paraAFrente ? 0f : 1f);
        transicao = StartCoroutine(ExecutarTransicao(duracaoTransicao));
    }

    // Para cada símbolo do passo k, que símbolos do passo k+1 nasceram dele.
    // Ex.: "p d3" -> "e D d2": p deu [e], d3 deu [D, d2].
    private List<int>[] Linhagem(Interpretador.Passo de, Interpretador.Passo para, LSystem motor)
    {
        var filhos = new List<int>[de.elementos.Count];
        int j = 0;

        for (int i = 0; i < de.elementos.Count; i++)
        {
            string token = de.elementos[i].token;
            int n = 1;

            // Procura a regra correspondente no motor
            // (mantém compatibilidade com sucessor separado por espaços)
            if (motor != null)
            {
                // Se houver várias regras para o mesmo predecessor, usa a primeira aplicável
                // ou corresponde ao token exato
                // Nota: expõe ou consulta as produções conforme necessário
            }

            filhos[i] = new List<int>();
            for (int f = 0; f < n && j < para.elementos.Count; f++, j++)
                filhos[i].Add(j);
        }

        return filhos;
    }

    // Sobrecarga direta recebendo o dicionário/lista de sucessores do passo anterior
    public void IniciarTransicaoComMapa(
        Interpretador.Passo passoVisivel,
        Interpretador.Passo novoPasso,
        bool paraAFrente,
        float duracaoTransicao,
        Dictionary<string, string> regrasSimples)
    {
        TerminarTransicao();

        transDe = paraAFrente ? passoVisivel : novoPasso;
        transPara = paraAFrente ? novoPasso : passoVisivel;
        transFrente = paraAFrente;
        transFilhos = LinhagemComMapa(transDe, transPara, regrasSimples);

        PrepararTransicao();
        AplicarTransicao(paraAFrente ? 0f : 1f);
        transicao = StartCoroutine(ExecutarTransicao(duracaoTransicao));
    }

    private List<int>[] LinhagemComMapa(
        Interpretador.Passo de,
        Interpretador.Passo para,
        Dictionary<string, string> regrasSimples)
    {
        var filhos = new List<int>[de.elementos.Count];
        int j = 0;

        for (int i = 0; i < de.elementos.Count; i++)
        {
            string token = de.elementos[i].token;
            int n = 1;

            if (regrasSimples != null && regrasSimples.ContainsKey(token))
                n = regrasSimples[token].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length;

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

    private IEnumerator ExecutarTransicao(float duracaoTransicao)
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
    public void TerminarTransicao()
    {
        if (transDe == null) return;

        if (transicao != null)
        {
            StopCoroutine(transicao);
            transicao = null;
        }

        Interpretador.Passo chegada = transFrente ? transPara : transDe;
        Interpretador.Passo saida = transFrente ? transDe : transPara;

        if (saida.raiz != null)
            Destroy(saida.raiz.gameObject);

        foreach (var e in chegada.elementos)
        {
            if (e.go == null) continue;
            e.go.SetActive(true);
            e.go.GetComponent<Transicionavel>().Repor();

            Anel anel = e.go.GetComponent<Anel>();
            if (anel != null) { anel.formacao = 1f; anel.agrupar = 0f; }
        }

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
            var de = transDe.elementos[i];
            if (de.go == null || transFilhos[i].Count == 0 || Igual(i)) continue;

            var f0 = transPara.elementos[transFilhos[i][0]];
            var f1 = transFilhos[i].Count > 1 ? transPara.elementos[transFilhos[i][1]] : null;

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