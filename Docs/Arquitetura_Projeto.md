# Arquitetura do Projeto — Sistema Planetário Procedural (Unity / URP)

Simulador 3D de formação e evolução de sistemas planetários em **Unity (URP)**. A arquitetura separa os controlos globais (**Core & UI**), dois motores independentes de **L-System** (**Fase 1** determinística com transições animadas e **Fase 2** estocástica/paramétrica com tartaruga 3D, órbitas e física newtoniana) e uma **Biblioteca Visual** partilhada que gera todas as geometrias, texturas e partículas procedurais em runtime.

---

## 1. Arquitetura Macro (Top-Down)

```mermaid
flowchart TD
    subgraph CORE["Core e UI"]
        GF["GestorFases\n(alterna Fase 1 / Fase 2)"]
        CAM["CameraController\n(câmara orbital livre)"]
        UI["RadialLayout + SliderValueDisplay\n(disposição em arco e HUD)"]
        SUI["SimulacaoUI\n(controlo Fase 1)"]
    end

    subgraph MOTORES["Motores L-System"]
        LS1["LSystem\n(derivação determinística)"]
        CFG["ConfiguracaoFase2\n(parser físico e regras)"]
        LS2["LSystemEstocastico\n(sorteio por peso + RNG)"]
    end

    subgraph INTERP["Interpretadores"]
        INT1["Interpretador\n(tokens -> Passo)"]
        TR["Transicoes\n(interpolação entre passos)"]
        INT2["InterpretadorFase2\n(tartaruga 3D -> PassoCena)"]
    end

    subgraph FASE2["Simulação Fase 2 e Nave"]
        SF2["SimulacaoFase2\n(orquestrador Fase 2)"]
        ANIM["AnimadorOrbitalFase2\n(órbitas e rotação por linhagem)"]
        ILUM["IluminacaoSistemaFase2\n(luz única da estrela)"]
        LIN["LinhasOrbitaFase2\n(LineRenderer das órbitas)"]
        NAVE["NaveEspacialFase2\n(física gravitacional e colisão)"]
    end

    subgraph VISUAIS["Biblioteca Visual e Shader"]
        CORPOS["Corpos Celestes\n(Nuvem, ProtoEstrela, Estrela,\nDisco, Anel, Planetesimal,\nProtoPlaneta, Planeta, Lua)"]
        AUX["Auxiliares\n(Orbita, Transicionavel,\nTexturas, VisualUtils)"]
        SH["Atmosfera.shader\n(Fresnel aditivo em URP)"]
    end

    GF --> SUI
    GF --> SF2
    GF --> NAVE
    SUI --> LS1
    SUI --> INT1
    SUI --> TR
    TR --> INT1

    SF2 --> CFG
    SF2 --> LS2
    LS2 --> CFG
    SF2 --> INT2
    SF2 --> ANIM
    SF2 --> ILUM
    SF2 --> LIN
    SF2 --> NAVE

    NAVE -. "alterna (tecla V)" .-> CAM
    ILUM --> CORPOS
    INT1 --> CORPOS
    INT1 --> AUX
    INT2 --> CORPOS
    NAVE --> AUX
    CORPOS --> AUX
    CORPOS --> SH
```

---

## 2. Pipeline de Execução (Fase 1 vs. Fase 2)

```mermaid
flowchart LR
    subgraph F1["Fase 1 — L-System Determinístico"]
        direction LR
        TXT1["Assets/Config/\nPlanetSystem.txt"] --> M1["LSystem\nCarregarFicheiro / AvancarPasso"]
        M1 --> I1["Interpretador\nConstruirPasso(palavra, radius)"]
        I1 --> T1["Transicoes\nIniciarTransicaoComMapa"]
        T1 --> R1["Cena 3D Fase 1\n(Orbita + Transicionavel)"]
    end

    subgraph F2["Fase 2 — L-System Estocástico e Física"]
        direction LR
        TXT2["Assets/Config/\n1 / 2 / 3ConfigFase2.txt"] --> P2["ConfiguracaoFase2\nCarregarTexto"]
        P2 --> M2["LSystemEstocastico\nAvancarPasso / SortearPorPeso"]
        M2 --> I2["InterpretadorFase2\nConstruirPasso -> PassoCena"]
        I2 --> A2["AnimadorOrbitalFase2\nRegistarPasso / Update"]
        I2 --> L2["IluminacaoSistemaFase2\nAjustarParaPasso"]
        I2 --> O2["LinhasOrbitaFase2\nCriarParaPasso"]
        I2 --> N2["NaveEspacialFase2\nDefinirCorposAtratores"]
    end
```

---

## 3. Grafo de Cena e Hierarquia de Referenciais (Tartaruga 3D)

Na **Fase 2**, `InterpretadorFase2` interpreta comandos de tartaruga (`ff`, `x±`, `y±`, `z±`) e usa uma pilha (`[_` e `_]`) para criar referenciais locais filhos de `pivotOrbita`, garantindo que luas e anéis planetários acompanham a órbita do planeta sem herdar a sua rotação própria.

```mermaid
flowchart TD
    RAIZ["Passo_F2_k\n(Referencial Global)"]
    NV["Nv_n\n(Nuvem: Bruma + Po)"]
    EST["Ea_n / Eb_n\n(Estrela / ProtoEstrela +\nCorpoEstelarInfo + Point Light)"]
    G1["G1_n / R1_n\n(Disco / Anel no plano h, l)"]

    PIV_P["Orbita_Pa_n\n(Pivot rotativo em Y — órbita beta)"]
    CORPO_P["Pa_n\n(CorpoEstelarInfo + rotação alfa)"]
    VIS_P["Visual\n(Planeta: Superficie, Nuvens,\nAtmosfera com Atmosfera.shader)"]

    REF["Referencial_n\n(empilhado via [_ ... _],\nfilho de pivotOrbita)"]
    PIV_L["Orbita_La_n\n(Pivot rotativo em Y)"]
    CORPO_L["La_n\n(CorpoEstelarInfo)"]
    VIS_L["Visual\n(Lua: Superficie)"]
    ANEL_L["R1_n\n(Anel local ao planeta)"]

    RAIZ --> NV
    RAIZ --> EST
    RAIZ --> G1
    RAIZ --> PIV_P
    PIV_P --> CORPO_P
    CORPO_P --> VIS_P
    PIV_P --> REF
    REF --> PIV_L
    PIV_L --> CORPO_L
    CORPO_L --> VIS_L
    REF --> ANEL_L
```

> **Nota (Fase 1):** em `Interpretador.ConstruirPasso`, a árvore é mais simples: `Passo k` é pai direto de `n`, `p`, `e`, `d3/d2/d1`, `D` e dos corpos `M/N/P` (que usam o componente `Orbita`); as luas `l` são colocadas pela pilha `[ ]` como filhas diretas do corpo pai, e cada elemento principal recebe `Transicionavel`.

---

## 4. Ciclo da Nave Espacial (Fase 2 — `NaveEspacialFase2`)

```mermaid
flowchart TD
    subgraph FIX["FixedUpdate (Física a passo fixo)"]
        INP["LerForcaPropulsao\n(W / S / Space / C)"]
        GRAV["CalcularForcaGravitacionalTotal\n(F = G * m_nave * m_corpo / r^2)"]
        INTG["Euler Semi-Implícito\n(atualiza velocidade e position)"]
        COL{"ResolverColisoes\n(dist menor que raio + margem)?"}
        RES["BloquearEDeslizar / Ressaltar\n(corrige posição e velocidade)"]
        EXP["Explodir + CriarExplosao\n(partículas, luz, ReiniciarEstado)"]

        INP --> INTG
        GRAV --> INTG
        INTG --> COL
        COL -- "Estrela ou explodir ativo" --> EXP
        COL -- "Modo deslizar / ressaltar" --> RES
    end

    subgraph UPD["Update (Controlo e Efeitos)"]
        ROT["Rotação local\n(A/D yaw, R/F pitch, Q/E roll)"]
        AT["Atalhos de teclado\n(V câmara, N reiniciar, X travar)"]
        EFE["AtualizarEfeitos\n(chamas, luzes bombordo/estibordo,\nSetaGravidade)"]
        ROT --> EFE
        AT --> EFE
    end

    subgraph CAM["LateUpdate e HUD"]
        PER["Câmara de perseguição\n(Lerp/Slerp, desativa CameraController)"]
        HUD["OnGUI / hudText\n(Velocidade, |g|, corpoMaisForte, Massa)"]
    end
```

---

## 5. Mapa de Responsabilidades por Script

### `Assets/Scripts/Core/`
| Script | Responsabilidade | Principais métodos / algoritmos a explicar |
|---|---|---|
| `GestorFases.cs` | Alterna a ativação da cena, Canvas e HUD entre a Fase 1 e a Fase 2. | `AlternarFase()`, `AtivarFase(bool)` |
| `CameraController.cs` | Controla a câmara orbital livre em torno de um alvo (rotação, zoom e pan). | `LateUpdate()` (esféricas + bloqueio UI via `EventSystem`), `UpdateCameraPosition()` |

### `Assets/Scripts/UI/`
| Script | Responsabilidade | Principais métodos / algoritmos a explicar |
|---|---|---|
| `RadialLayout.cs` | Posiciona botões filhos de UI ao longo de um arco circular configurável. | `CalculateLayout()`, `OnValidate()` (trigonometria `Cos`/`Sin` entre `startAngle` e `endAngle`) |
| `SliderValueDisplay.cs` | Atualiza um `TextMeshProUGUI` com o valor inteiro arredondado de um `Slider`. | `Update()` (`Mathf.RoundToInt`) |

### `Assets/Scripts/Fase1/`
| Script | Responsabilidade | Principais métodos / algoritmos a explicar |
|---|---|---|
| `LSystem.cs` | Carrega regras determinísticas de `PlanetSystem.txt` e gere o histórico de passos. | `CarregarFicheiro()`, `DerivarUmaVez()`, `AvancarPasso()`, `RecuarPasso()` |
| `Interpretador.cs` | Traduz a palavra da Fase 1 em objetos 3D com sementes determinísticas e pilha `[ ]` para luas. | `ConstruirPasso()`, `Semente()` (hash determinístico por símbolo/órbita/lua) |
| `SimulacaoUI.cs` | Liga os botões/slider da Fase 1 ao `LSystem`, `Interpretador` e `Transicoes`. | `PlaySystem()`, `NextStep()`, `PreviousStep()`, `ResetSystem()`, `MudarDePasso()` |
| `Transicoes.cs` | Anima suavemente escala, transparência, luzes e agrupamento de rochas entre passos da Fase 1. | `IniciarTransicaoComMapa()`, `CopiarOrbitas()`, `AplicarTransicao()`, `Suave()`, `Troco()` |

### `Assets/Scripts/Fase2/`
| Script | Responsabilidade | Principais métodos / algoritmos a explicar |
|---|---|---|
| `ConfiguracaoFase2.cs` | Faz o parsing sequencial de constantes físicas, axioma e produções estocásticas com `alfa`/`beta`. | `CarregarTexto()` (linhas 1–8 + blocos `peso pred -> sucessor` e pares `(alfa, beta)`) |
| `LSystemEstocastico.cs` | Deriva palavras estocásticas por peso preservando RNG e linhagem entre passos. | `Inicializar()`, `AvancarPasso()`, `RecuarPasso()`, `DerivarListaSimbolos()`, `SortearPorPeso()` |
| `InterpretadorFase2.cs` | Interpreta a palavra da Fase 2 com geometria da tartaruga 3D e referenciais empilhados `[_ _]`. | `EstadoTartaruga.RodarEmEixo()`, `ConstruirPasso()` (pivots orbitais e `CorpoEstelarInfo`) |
| `SimulacaoFase2.cs` | Orquestra a Fase 2 (dropdown de configs, inputs de sementes, velocidade logarítmica e cena). | `SelecionarConfigPorIndice()`, `AplicarVelocidade()`, `ReconstruirPassoAtual()`, `AtualizarUI()` |
| `AnimadorOrbitalFase2.cs` | Atualiza órbita (`beta`) e rotação própria (`alfa`) mantendo fases por linhagem. | `FaseInicial()` (RNG por linhagem), `RegistarPasso()`, `Update()`, `Aplicar()` |
| `IluminacaoSistemaFase2.cs` | Isola a estrela como única fonte de luz e equilibra a sua intensidade em escala logarítmica. | `AplicarAmbiente()`, `AjustarParaPasso()` (`intensidade = iluminanciaMedia * dPerto * dLonge`) |
| `LinhasOrbitaFase2.cs` | Desenha círculos com `LineRenderer` nos referenciais orbitais (alternável na tecla `O`). | `CriarParaPasso()`, `CriarLinha()`, `AplicarVisibilidade()` |
| `NaveEspacialFase2.cs` | Simula uma nave 3D com gravidade N-corpos, propulsão, colisões, explosões e câmara dedicada. | `FixedUpdate()`, `CalcularForcaGravitacionalTotal()`, `ResolverColisoes()`, `Explodir()`, `ConstruirVisual()` |

### `Assets/Scripts/Visuals/` e `Assets/Art/Shaders/`
| Script / Shader | Responsabilidade | Principais métodos / algoritmos a explicar |
|---|---|---|
| `Nuvem.cs` | Gera a nebulosa difusa (`n` / `Nv`) com partículas de bruma e pó em distribuição gaussiana. | `Construir()`, `PosicaoAleatoria()` (distribuição normal achatada em Y) |
| `ProtoEstrela.cs` | Gera a proto-estrela (`p` / `Eb`) com núcleo emissivo, luz fraca e casulo de gás em espiral. | `Construir()`, `Update()`, `PosicaoCasulo()` (espiral em coordenadas esféricas achatadas) |
| `Estrela.cs` | Gera a estrela madura (`e` / `Ea`) com granulação, dois halos e `Point Light` ajustável. | `Construir()`, `AjustarLuz()` (adaptação para atenuação $1/d^2$ no URP) |
| `Disco.cs` | Gera o disco protoplanetário (`d3`..`d1` / `G1`) com gradiente térmico e rotação diferencial. | `Construir()` (amostragem uniforme em área $\sqrt{r_i^2 + u(r_e^2 - r_i^2)}$), `Update()` |
| `Anel.cs` | Renderiza centenas de rochas 3D (`D` / `R1`) com `Graphics.DrawMeshInstanced` e animação de coalescência. | `Construir()`, `Update()`, `MatrizEmTransicao()` (GPU Instancing até 1023 rochas) |
| `Planetesimal.cs` | Gera uma rocha low-poly irregular (`M` / `Pc`) rodeada por poeira em contra-rotação. | `Construir()`, `Update()` (malha `MalhaRocha` + casca de partículas) |
| `ProtoPlaneta.cs` | Gera o proto-planeta (`N` / `Pb`) com crosta escura e canal de emissão de lava. | `Construir()` (`Texturas.Manchas` + `Texturas.SoFendas` emissiva + halo de calor) |
| `Planeta.cs` | Gera o planeta terrestre (`P` / `Pa`) com oceanos/continentes, camada de nuvens e atmosfera Fresnel. | `Construir()` (escala aplicada ao filho `Visual` + `Shader.Find("SistemaPlanetario/Atmosfera")`) |
| `Lua.cs` | Gera uma lua com crateras (`l` / `La`) e configura automaticamente a sua órbita inclinada na Fase 1. | `Construir()`, `Update()` (`Texturas.Crateras` + parâmetros escalonados por `indice`) |
| `Orbita.cs` | Move um corpo em círculo inclinado em torno do objeto pai na Fase 1. | `Update()`, `AtualizarPosicao()`, propriedade `Angulo` |
| `Transicionavel.cs` | Expõe controlo uniforme de escala, alfa de partículas e brilho de luzes para `Transicoes`. | `Registar()`, `Alfa()`, `Brilho()`, `Escala()`, `Repor()`, `EDeUmaLua()` |
| `Texturas.cs` | Pinta proceduralmente em CPU texturas `512x256` sem costura horizontal (`wrapModeU = Repeat`). | `Manchas()`, `SoFendas()`, `Crateras()`, `Terra()`, `Nuvens()`, `Misturar()` |
| `VisualUtils.cs` | Partilha criação de textura suave, materiais URP/Built-in, partículas estáticas e malhas de rocha. | `MaterialParticulas()`, `MaterialComLuz()`, `MalhaRocha()`, `Gauss()`, `CriarSistema()` |
| `Atmosfera.shader` | Shader Fresnel aditivo transparente que cria o brilho azulado na borda dos planetas. | `vert` / `frag`: $f = (1 - \max(0, \hat{n} \cdot \hat{v}))^{\text{Potencia}}$ |
