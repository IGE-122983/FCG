# Visuais do Sistema Planetário (Unity)

Um script C# por elemento, cada um na sua pasta. Todos dependem da pasta `Comum`.
Não há materiais, texturas nem modelos para importar: tudo é gerado em código.
Funciona em projetos **Built-in** e **URP**.

Todos os ficheiros estão numa só pasta:

| Ficheiro | Símbolo | Variação |
|---|---|---|
| `VisualUtils.cs`, `Texturas.cs`, `Orbita.cs`, `Atmosfera.shader` | — | comuns (obrigatórios) |
| `Nuvem.cs` | `n` | V1 Nebulosa difusa |
| `ProtoEstrela.cs` | `p` | V2 Casulo de gás |
| `Estrela.cs` | `e` | V1 Sol clássico |
| `Disco.cs` | `d3 d2 d1` | V2 Gás quente em gradiente |
| `Anel.cs` | `D` | V2 Anel de rochas |
| `Planetesimal.cs` | `M` | V5 Rocha com poeira |
| `ProtoPlaneta.cs` | `N` | V1 Bola de magma |
| `Planeta.cs` | `P` | V1 Terrestre |
| `Lua.cs` | `l` | V1 Cinzenta com crateras |

## 1. Adicionar ao projeto
1. Copiar a pasta inteira para `Assets/Scripts/`.
2. **Só para o build final:** mover o `Atmosfera.shader` para uma pasta chamada `Resources` (ex.: `Assets/Resources/`),
   ou juntá-lo em `Always Included Shaders` (ver ponto 5). No editor funciona em qualquer sítio.
3. Esperar que o Unity compile (Console sem erros).

## 2. Testar um elemento sozinho
1. Cena nova: `GameObject > Create Empty`, posição (0,0,0).
2. `Add Component` e escrever o nome do script (ex.: `Estrela`).
3. Câmara: posição (0, 3, -10), a olhar para o centro; **Clear Flags / Background = Solid Color preto**.
4. **Play**. Os valores (raio, partículas, velocidades) ajustam-se no Inspector.

Para ver os corpos iluminados (M, N, P, l), pôr também uma `Estrela` na cena, porque é ela que tem a luz do sistema.
A `Directional Light` que vem por defeito na cena pode ser apagada.

## 3. Tamanhos sugeridos (com r = 4, como no mockup)
| Elemento | Chamada |
|---|---|
| Nuvem | `Configurar(3.5f * r)` |
| Proto-estrela | `Configurar(0.7f)` |
| Estrela | `Configurar(1.1f)` |
| Disco d_k | `Configurar(raioInterior, (k + 0.5f) * r)` |
| Anel | `Configurar(r * i)` |
| Planetesimal | `Configurar(0.25f)` |
| Proto-planeta | `Configurar(0.45f)` |
| Planeta | `Configurar(0.7f)` |
| Lua | `Configurar(0.13f, 1.25f, indiceLua)` |

M < N < P em tamanho, como pede o enunciado.

## 4. Ligar ao intérprete da palavra (esboço)
O intérprete percorre a palavra e cria um objeto por símbolo. `i` conta as órbitas
(cada `D`, `M`, `N` ou `P` ocupa a órbita seguinte). Os `[ ]` usam uma pilha:
o corpo antes do `[` passa a ser o pai das luas desse ramo.

```csharp
using System.Collections.Generic;
using UnityEngine;
using SistemaPlanetario.Visuais;

// raiz = Transform vazio onde vive a cena; r = incremento do raio
int i = 0;
Transform ultimoCorpo = null;
var pilha = new Stack<Transform>();
var luasPorCorpo = new Dictionary<Transform, int>();

foreach (var s in palavra)
{
    GameObject go = new GameObject(s.id);
    go.transform.SetParent(raiz, false);

    switch (s.id)
    {
        case "n": go.AddComponent<Nuvem>().Configurar(3.5f * r); break;
        case "p": go.AddComponent<ProtoEstrela>().Configurar(0.7f); ultimoCorpo = go.transform; break;
        case "e": go.AddComponent<Estrela>().Configurar(1.1f);      ultimoCorpo = go.transform; break;

        case "d3": case "d2": case "d1":
            int k = s.id[1] - '0';
            go.AddComponent<Disco>().Configurar(r * (i + 0.5f), (k + 0.5f) * r);  // a ajustar à vossa interpretação
            break;

        case "D": i++; go.AddComponent<Anel>().Configurar(r * i); break;

        case "M": case "N": case "P":
            i++;
            if (s.id == "M") go.AddComponent<Planetesimal>().Configurar(0.25f);
            if (s.id == "N") go.AddComponent<ProtoPlaneta>().Configurar(0.45f);
            if (s.id == "P") go.AddComponent<Planeta>().Configurar(0.7f);
            var o = go.AddComponent<Orbita>();
            o.raio = r * i;
            o.velocidade = 40f / Mathf.Pow(i, 1.5f);   // órbitas de fora mais lentas
            o.faseInicial = i * 97f;
            ultimoCorpo = go.transform;
            break;

        case "[": pilha.Push(ultimoCorpo); Object.Destroy(go); break;
        case "]": pilha.Pop();             Object.Destroy(go); break;

        case "l":
            Transform pai = pilha.Peek();
            go.transform.SetParent(pai, false);                // a lua é filha do corpo pai
            luasPorCorpo.TryGetValue(pai, out int n);
            go.AddComponent<Lua>().Configurar(0.13f, 1.25f, n);
            luasPorCorpo[pai] = n + 1;
            break;
    }
}
```

## 5. Se aparecer cor-de-rosa no build final (standalone)
O Unity pode deixar de fora do build os shaders que só são pedidos por código.
`Edit > Project Settings > Graphics > Always Included Shaders` e juntar:
- **Ambos:** `SistemaPlanetario/Atmosfera`
- **URP:** `Universal Render Pipeline/Particles/Unlit`, `Universal Render Pipeline/Lit`, `Universal Render Pipeline/Unlit`
- **Built-in:** `Particles/Standard Unlit`, `Standard`, `Unlit/Texture`

## 6. Extra opcional: Bloom
Com Bloom a estrela e a lava ficam muito melhores.
URP: `GameObject > Volume > Global Volume` → `Add Override > Post-processing > Bloom`, e ligar **Post Processing** na câmara.

## Nota para o ficheiro de referências
Código gerado com apoio de IA (Claude, Anthropic), revisto e integrado pelo grupo.
Está todo comentado para poder ser explicado linha a linha na oral.
