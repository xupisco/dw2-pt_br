# Tradução pt-BR — plano

Mod nosso, só de texto, AGPL-3.0. O texto base vem da tradução de isyuricunha
(https://github.com/isyuricunha/distant-worlds-2-traducao-portugues-brasileiro, AGPL-3.0, commit `86165046`),
com crédito no README e na Workshop.

## Por que não usar o mod dele como está

- É um mod de dados nativo: cópias inteiras dos arquivos de `data\`. Os XMLs levam os números junto e estão
  defasados: `ComponentDefinitions` tem 1.857 linhas de dados diferentes do jogo atual (ex.: `WeaponInterceptEnergyPerShot`),
  `ResearchProjectDefinitions` 132 (faltam blocos `ShipHullValues`). Quem usa joga com balanceamento antigo.
- O `GameText.txt` dele é bom: 6.903 das 7.529 chaves atuais (2026-11-30), 40 linhas iguais ao inglês, um placeholder perdido.

## Abordagem

- `TextResolver` (DistantWorlds.Types): `_Text` (IDictionary), `LoadText`, `ParseStream`, `GetText`, `Freeze`.
- O mod lê `text\GameText.pt-BR.txt` com o `ParseStream` do próprio jogo, escreve por cima de `_Text` e
  também responde no postfix do `GetText`.
- XMLs: aplicar nomes e descrições por id depois que o jogo carrega (nunca copiar arquivos de dados).

## Etapas

- [x] Sonda 0.0.1: GameText dele inteiro, log de `LoadText`/`Freeze`/chaves faltando, marcas `^` (traduzido) e `~` (inglês). (2026-11-30)
- [x] Teste no jogo (2026-11-30, launcher, save carregado):
  - Acentos e maiúsculas acentuadas aparecem (CONFIGURAÇÕES, CRÉDITOS, Íons). **confirmado**
  - O mod inicia antes do texto: `_Text` vazio no início; o jogo enche sem passar pelo `LoadText` público e
    no `Freeze` troca por `FrozenDictionary` (7.525 chaves). Escrever em `_Text` não serve; o postfix do
    `GetText` cobre a interface. **confirmado**
  - 34 chaves faltando em ~3 min de jogo (menu, novo jogo, mensagens, pesquisa); 2 delas o próprio jogo
    não tem (`Refuel`, `Repair` → "KEY NOT FOUND").
  - Sem marca (vêm dos XMLs, `Galaxy.*Static`): cascos, componentes, projetos de pesquisa, recursos,
    nomes das DLCs no menu. Os XMLs dele têm `<ComponentId>`/`<ResearchProjectId>` + `<Name>`: dá para
    extrair id → nome e aplicar por id.
  - Textos compostos mostram `^^` (um `GetText` formatado dentro de outro): artefato da marca, não erro.
  - Estouros de espaço: "Porto Espacial Pequeno" cortado na coluna Função; "COMBUSTÍ"; botões de 3 linhas
    em Projetos; "Tamanho"/"Requisito de Tripulação" e "Defesa contra Íons de Componentes" sobrepostos no
    tooltip de pesquisa. Precisam de formas curtas.
  - Números seguem o formato inglês (3,135); não mexer por ora.
  - Pedidos de facção (quests) criados antes do mod ficam em inglês e sem marca, mesmo com as chaves
    traduzidas ("Quest General Title Research"): o texto é montado na criação e fica gravado no save.
    Mensagens e eventos novos saem em português. Num save antigo, o que já existia continua em inglês.
  - Nomes dentro de mensagens novas (pesquisa roubada "Basic Target Tracking", "Large Mining Station" no
    conselheiro) também vêm dos XMLs.
- [x] 0.0.2: nomes e descrições dos dados (`text\data\*.json`, gerados por `tools\build-data.ps1` a partir dos
  XMLs dele, só campos de texto). Aplicados por tipo + id + inglês esperado nos estáticos (`Galaxy.*Static`) e
  nas cópias da galáxia; o inglês volta antes de salvar (`DWGame.SaveGame`/`BeginSaveGame`) e a tradução
  volta no `EndSaveGame`. Uma versão só para jogo base e DLCs: sem a DLC, as entradas dela não acham nada.
  Fora de propósito: `Race.Name` (nomeia arquivos: `dialog\human.txt`, `policy\Human.xml`), eventos,
  salas de personagem e modelos de frota/exército (outros dados se referem a eles pelo nome; o mod dele
  traduziu até `Atuuk_Default` → `Atuuk_Padrão`). 3 descrições de eventos de colônia têm inglês novo e ficaram
  de fora. (2026-11-30)
  - Testado no jogo (2026-11-30): 2.956 textos na abertura; ao carregar, o jogo troca os estáticos pela cópia
    do save (inglês) e o mod traduz de novo; ao salvar, inglês no `BeginSaveGame` (thread 1), o save é escrito
    no `SaveGame` (thread 8) e a tradução volta no `EndSaveGame`. Árvore e tooltips de pesquisa, componentes
    e recursos em português. **confirmado**
  - Oferta comercial com "Early Pulse Weapons" em inglês: texto montado na criação (como os pedidos de facção).
  - Faltam no texto dele: 7 itens espaciais novos (`SpaceItemDefinition` 58–64, "Abandoned Cruiser"...).
  - Rótulos longos sobrepostos no tooltip de componente: `CrewRequirement`, `WeaponInterceptDamageSeeking`,
    `WeaponInterceptComponentTargetingBonus`, `WeaponInterceptEnergyPerShot`, `WeaponInterceptFireRate`.
- [x] 0.0.3: `text\GameText.pt-BR.overrides.txt` (nosso, aplicado por cima do texto dele): 12 rótulos curtos
  (tooltip de componente, tela da colônia), "Iniciar Pesquisa de Naufrágio" → "Pesquisa Acelerada" (erro dele),
  as 33 chaves que faltaram no log. `[Cça]`/`[Cç]` → `[Caça]` no gerador (`$fixes`). (2026-11-30) Testada pelo
  Leandro com as marcas desligadas (`ptbr.json` apagado): painéis da colônia, economia, financiamento,
  personagens, recursos, modelos de frota e projetos revisados caso a caso.
- [x] 0.0.4 (2026-11-30): revisão dos painéis (144 entradas no arquivo de ajustes).
  - Formas curtas: "Manut." (despesas e bônus), "Veloc. Constr." (bônus), "Porto Esp. Pequeno/Médio/Grande",
    Impostos, Fluxo Privado, Excedente Livre, Custo, Quantidade, Criado em, Atualiz. de Casco,
    "Marcar como…" nos botões de Projetos, "Frotas ociosas: {0}" (o jogo não tem plural).
  - Termos unificados: **Nave-Tanque** (ele misturava Petroleiro, Navio-Tanque, Tanque de Combustível; 14 textos
    e 29 cascos, regra no gerador), **Nave-Almirante** para Flag Ship (ele misturava Capitânia/Almirante/
    Bandeira; "Nave Capital" confundiria com Capital Ship), **Fadiga de Guerra**.
  - Mantidos: Destroyer, [P]/[M]/[G], Desgaste→Fadiga só, Contra-Inteligência (Contraespionagem não ganha espaço).
  - Novos dados: características especiais dos governos (`FeatureExplanations`, lista de textos; o mod agora
    traduz `Campo#índice`), em `text\data\ours\` (nosso, não gerado); 7 itens abandonados; modelos de frota e
    exército (por id, nada os referencia pelo nome).
  - Chaves novas do jogo: políticas (raças secundárias, estratégia padrão), Modo Cabine, bandeiras de território,
    relações com piratas solitários. *Overlay* = "Sobreposição", como no texto dele.
- [x] 0.0.5 (2026-11-30): revisão completa do texto.
  - `GLOSSARIO.md` (termos e estilo decididos com o Leandro); `tools\check-text.ps1` (verificador mecânico);
    o arquivo de ajustes foi incorporado ao texto principal (`tools\merge-overrides.ps1`); o original dele fica em
    `reference\upstream\GameText.pt-BR.txt`.
  - Revisão de leitura das 6.906 linhas em 8 lotes paralelos: ~590 correções (termos, sentido invertido,
    parágrafos que faltavam, tags e placeholders perdidos, concordância, pontuação). Das linhas já aprovadas
    pelo Leandro, só entrou o que segue o glossário; "Atualização" (cabeçalho) ficou.
  - As 550 chaves sem tradução (conteúdo novo: Pirata Solitário, ShadowNet, contratos...) traduzidas.
  - Termos unificados depois: Raid = Incursão, Privateering = Pirataria / Contrato de Pirataria, Scanner,
    Core = Núcleo (também nos dados, por regra no gerador). Verificador: 0 sem tradução, só abreviações e
    falsos positivos.
  - Ordem "Planeta Gigante Gasoso" / "Lua Gelada": postfix em `TextHelper.ResolveOrbTypeDescription` com tabela
    `text\OrbTypeDescription.json` (concordância de Lua). Falta confirmar no jogo que é esse o método.
  - `Return` = Devolver (prisioneiro); `ptbr.json` `"watch": ["Return"]` registra no log quem mais usa a chave.
  - Dados: `\n` real da tradução dele trocado pelo `\n` literal do jogo.
  - No jogo (0.0.5): "Gigante Gasoso Planeta" → "Planeta Gigante Gasoso" pelo `ResolveOrbTypeDescription`.
    **confirmado**. `Return` só pedido por `CharacterPanel` (botão de devolver personagem). **confirmado**
- [x] 0.0.6 (2026-11-30): Galactopédia (105 artigos + títulos; busca por título traduzida), dicas
  (`Galaxy.HintText`), diálogos das raças (`DialogSystem.LoadFile`), tour (86 passos); 111 frases sem
  "um(a)/o(a)"; Conselheiro, "{0}: {1}" na automação. Instalada; falta testar no jogo.
- [x] 0.0.7 (2026-11-30): eventos (chave = Name em inglês; Title, Description e MessageTitle/Description/
  ChoiceButtonText das ações, caminhos `Lista#i.Campo`), descrições dos 33 tipos de astro, títulos de estrela/planeta
  na Galactopédia, governos de IA (`id: null`, pelo inglês), HP/Combust./Veloc., Avariados/Destruídos/Inativos.
- [x] 0.0.8 (2026-11-30): revisão por prioridade (o jogo base).
  - Eventos do jogo base: 1.312 textos; 228 sem tradução traduzidos (142 botões de escolha + trechos com
    inglês novo), ~165 corrigidos; em `text\data\ours\GameEvent.json` (por cima do gerado).
  - Galactopédia: 80 artigos corrigidos (termos, rótulos iguais aos do jogo, trechos em inglês, "afastado").
  - Diálogos: 336 linhas (tratamento você/vocês uniforme por raça, pontuação, sentido; Zenox com a ordem
    invertida de volta).
  - Picket = Vanguarda também nas explicações; "Propulsor sem Inércia Experimental"; "Projeto de Naves/Motores
    dos Guardiões".
- [x] 0.0.9 (2026-11-30): nomes de casco da tabela `tools\hull-names.json` (101 nomes; substantivo primeiro,
  tamanho concordando; eram 177 variações); "Planeta Continental" também onde o jogo monta a frase ao desenhar
  (prefixo nos 38 métodos de texto do `DrawingHelper`) **confirmado**; Paisagem (Scenery), Autodestruir (Scuttle),
  Obras (`Building`, só usado pelo `DrawPostScene`) **confirmado**, Escassez, "se oferece para nos vender"/"pede".
  - Depois (2026-11-30): Estoque (On Hand), Ocultar Não Usados; dica de corrupção com um item por linha (a altura
    da dica não conta as quebras automáticas: item que quebra empurra o último para fora); missão de frota
    "{0} alvos {1}".
  - Deixados como estão: cabeçalhos da tabela do tooltip de frota ("Encouraçado" corta, "Nave-Tanque" encosta no
    TOTAL; o jogo não tem nomes curtos de função); nomes de bases já construídas ("Ylisea Research Center",
    gravados no save). A conferir: se bases novas nascem com sufixo em inglês ("Research Center" não está no
    GameText).
- [x] Tour revisado (74 passos). [ ] Eventos das DLCs: traduzidos, não conferidos jogando (sem as DLCs).
- [x] **DLCs instaladas (2026-12-18, publicado na 0.3.0):** o Leandro comprou as DLCs; com os
  arquivos delas no `data\` o `check-data.ps1` achou 905 textos novos e 92 mudados (o texto de base já cobria a maior parte).
  - `check-data.ps1 -Export <pasta>` grava os textos que faltam por tipo (inglês inteiro; nos mudados, o par antigo em `was:`);
    `tools\merge-data.ps1` junta os traduzidos em `text\data\ours\<Tipo>.dlc.json` (acrescenta, nunca troca: o id que mudou de
    inglês guarda os dois pares). Depois: 0 novos, 0 mudados (sobra o "027" do Hull Plating, falso positivo antigo).
  - Traduzidos: eventos do Shadow Rising (395 textos) e das raças das DLCs, artefatos piratas, 23 equipamentos de nave
    (`EquipmentTemplates.xml`: `Artifact` com ids repetidos dos artefatos; ficam em `Galaxy.EquipmentTemplates`, que o mod já
    percorre; nomes de marca em inglês), governos piratas (títulos novos: Arquipirata, Temível Pirata, Lorde Almirante), cascos
    piratas (Evasivo, Rápido, de Ataque, de Incursão; por regra), pesquisas renomeadas, componentes com "[X]", recursos, tipos
    de planeta 40/41 (também no `OrbTypeDescription.json`), instalações piratas.
  - Galactopédia: Contracts, Playing as a Pirate, Playing as a Lone Pirate, Trading Points (Pontos de Negociação, como no GameText).
  - Tours: com o Shadow Rising o jogo lê `TourItems_SR.xml` (17 tours, cada linha recuada); `Extras.Same` compara linha a
    linha sem o recuo. 4 tours novos (26 passos); chave nova "Resource Trading as a Pirate" (o jogo não tem).
  - Unificados: Anarcópolis (o GameText tinha as duas grafias), Rede Criminal, Psíquico (era "Psiónico" em 5 pesquisas; regra no
    gerador), créditos com ponto ("[-50.000cr]").
  - Falta conferir no jogo: log "Tour [Basic Tour]: N texts translated" com o Shadow Rising; um equipamento e um evento pirata
    em português; título do tour "Comércio de Recursos como Pirata".
- [ ] Introdução do jogo novo (2026-12-02): as frases ("Our faction is known as the X. Our government is Y", "Our home
  colony is X, a Y in the Z system", "Our faction has primitive technology"...) estão no código do jogo, não no GameText
  (as chaves "Our faction is known as the X" existem mas o diálogo não as usa); só os valores vêm traduzidos. `Intro.cs`
  reescreve frase a frase no prefixo de `Dialog.SetText` e `ScrollablePanel.BindMarkupText` (o diálogo tem título,
  imagem, texto e botão "Let's get started"; qual dos dois recebe o texto, a conferir) e registra no log o antes e o
  depois ("Intro:"). Variantes não vistas (outros níveis de tecnologia, sem contato, base natal de pirata) ficam em
  inglês até aparecerem no log. Falta testar no jogo e decidir se precisa de claim no `dw2modlauncher.hooks.json`.
- [ ] Introdução, frases que faltavam (2026-12-21): os outros quatro níveis de tecnologia ("We have much advanced technology...", visto pelo Leandro na
  Frota de Refugiados), população mista, outras colônias, "Nearby are", guerra e facções no contato. As de tecnologia são frases fixas
  no código; as outras foram montadas pelos pedaços da DLL e testadas fora do jogo. Instalado; falta ver no jogo (só ao começar uma partida).
- [ ] Textos que não cabem (2026-12-02): estouram em tabelas (colunas de largura fixa), não em texto corrido.
  `tools\check-length.ps1` lista por grupo do GameText (690 com folga 2: radar, não lista de tarefas). Decidido
  com o Leandro: nada de abreviar em massa; marcar jogando. `Picker.cs` (só com `install.ps1 -Pick`, `"pick": true`):
  Ctrl+Alt+K com o mouse sobre um texto (Ctrl+Alt+T: a tela toda, para tooltips) grava em `data\Logs\DW2PtBr\marcados.txt` o português, chave, inglês, largura x caixa,
  textos sobrepostos e quem desenhou. Falta testar no jogo (coordenadas do mouse x desenho em tooltips).
- [ ] Nomes de bônus de planeta (2026-12-02): 157 nomes sem id em `OrbTypes.xml` (CommonBonuses > BonusRange >
  Descriptions, `{0}` = nome do planeta), copiados para `Orb.Bonuses[i].Description` e gravados no save.
  `text\PlanetBonuses.json` + `PlanetBonuses.cs`, aplicados no `Data.Apply` (tipos de astro e bônus dos planetas;
  inglês de volta antes de salvar). Falta conferir no jogo ("planet bonus names" no log).
- [ ] Antes de publicar a próxima versão: claims novas no `dw2modlauncher.hooks.json` (ShortLabels agora tem prefixo
  em todos os métodos de texto do `DrawingHelper` e nos `DrawComponentStats`/`DrawShipSummary`; Intro em
  `Dialog.SetText`/`ScrollablePanel.BindMarkupText`). Visto no launcher (2026-12-02): o `DrawShipSummary` bate com o
  prefixo do Settings Keeper que pula o original e desenha a própria grade; o nosso `EnterTable` passou a
  `Priority.First` para valer também nela, qualquer que seja a ordem de carga. Os `DrawStringDropShadow` "changed"
  eram só o postfix do Picker (`pick`): marcar as claims com o jogo instalado sem `-Pick`.
  Também novos: `DWGame.EndGenerateGame` (postfix) e `InitializeSinglePlayerGame` (prefix) no `Data`.
- [ ] Nomes de construções de eventos (2026-12-02): `text\FacilityNames.json` + `FacilityNames.cs` (35 nomes de
  `BuildFacility > GeneratedItemName`), fora os 23 que um evento procura depois por `ActionLocationItemName`.
  Junto, jogo novo traduzido no `EndGenerateGame` (antes só no primeiro autosave). Falta conferir no jogo
  ("facility names" e "after EndGenerateGame" no log).
- [ ] Nome da raça só na exibição ("Human" na população).
- [ ] Conferir no jogo a 0.1.3: "placed events" maior que zero no log ("Data translated after EndLoadGame") e um evento novo de ruína saindo em português.
- [ ] Trocar `_Text` por um `FrozenDictionary` já mesclado no `Freeze` (sem custo por chamada) e manter o postfix só para o que faltar.
- [x] Chaves do GameText: faltam 11 de 7.494 (2026-11-30: botões do gamepad, "destroyed/disabled/damaged",
  dois do modo Pirata Solitário, `TradeOfferItem Description Artifact`, `Note Contract Available`).
- [x] Galactopédia, diálogos, tour, dicas de carregamento.
- [x] Overview em pt-BR (no navegador, botão EN/PT; ver `..\Overview\I18N.md`).
- [x] Ordinal das frotas novas: `TextHelper.GetOrdinalNumberDescription` vira "4ª" (os quatro nomes que usam são
  femininos e o ordinal vai na frente: "4ª Frota de Invasão"). O log registra quem pede um ordinal, uma vez cada.
- [x] Workshop preparada (2026-11-30, 0.1.0): nome "Português do Brasil (pt-BR)", `description.bbcode` e
  `changelog.txt` em inglês, `dw2modlauncher.json` (uid), `preview.jpg` (`tools\build-thumbnail.ps1`). Assinatura:
  é do launcher (Settings, Signing your mods), não do mod; o `install.ps1` apaga a assinatura velha da pasta
  instalada. [x] Publicada na Workshop em 2026-11-30: `3848883367`, assinada (chave `a1431ffd…`, conta Steam
  ligada); `workshopId` e `dw2modlauncher.hooks.json` (as 14 claims do Settings Keeper) trazidos de volta. Republicada no mesmo dia com a descrição e o `shortDescription` em português (exceção à regra do inglês, pedido do Leandro).
  [x] **0.1.1 publicada** (2026-11-30, assinada): traços das raças, "Estrela Desconhecida", dica do tour que não saía (os nomes vistos nos dois idiomas), [Ftr] -> [Caça], Canhão de Granizo. Duas claims novas com o Settings Keeper (`ResolveMissionDescriptionComplete` e o `GetText` mudado) trazidas de volta no `dw2modlauncher.hooks.json`.
  [x] **0.1.2 publicada** (2026-12-01, assinada): filtro "Comb./Constr. em Uso" e os rótulos curtos da caixa de saúde da nave (ShortLabels). A claim do `GetText` com o Settings Keeper ganhou o postfix do ShortLabels (hash novo, revisada em 2026-12-01), trazida de volta no `dw2modlauncher.hooks.json`.
  [x] **0.1.3 publicada** (2026-12-01, assinada; manifestos sem mudança): eventos colocados na galáxia (cópia em `Orb.GameEvents` e `PlanetaryFacility.GameEvents`, guardada no save) traduzidos ao carregar e de volta em inglês antes de salvar; "Recursos em {0}". Mensagens já criadas continuam como foram escritas.
  [x] **0.1.4 publicada** (2026-12-02, assinada; manifestos sem mudança, instalada sem `-Pick`): nomes de bônus de planeta e de construções de eventos, jogo novo traduzido desde o `EndGenerateGame`, introdução (e o "Também por perto"), rótulos curtos nas tabelas. O launcher não gravou claims novas (o `DrawShipSummary` com o Settings Keeper continua sem claim): ver o item das claims acima.
  [x] **0.1.5 publicada** (2026-12-02, assinada): `EnterTable`/`Enter` com `__state`, para o finalizer só descontar se o prefixo rodou (um prefixo de outro mod que pule o original antes do nosso deixaria a profundidade negativa). Claims salvas pelo launcher depois da 0.1.4 (16, com o `DrawShipSummary` do Settings Keeper 1.0.60) trazidas para o repositório; o launcher não republica sem mudança. Instalada (DLL 0.1.5.0), jogada uma vez, `DrawShipSummary` remarcado (hash novo) e publicada; o `hooks.json` publicado voltou para o repositório.
  [x] **0.1.6 publicada** (2026-12-03, assinada; manifestos e `hooks.json` instalados iguais aos do repositório): a atualização de Research do jogo (cerca de 100 projetos novos ou renomeados, armas e cascos de caça com versões), "Naves de Ataque" em todo lugar, portos e cargueiros com (P)/(M)/(G), nomes de cargueiros como um conjunto, textos mais curtos onde transbordavam.
  [x] **0.1.7 publicada** (2026-12-03, assinada; manifestos e `hooks.json` instalados iguais aos do repositório): eventos colocados em impérios, naves, itens espaciais, criaturas, artefatos e personagens também traduzidos (as "Ordens Ancestrais" da Frota Fantasma), ACELERADO, Todos os Bônus, Qtd., Compartimento, Botão direito para cancelar. Falta ver no log a linha "Placed events beyond planets and facilities" num save carregado.
- [x] Compatibilidade com o Settings Keeper 1.0.58 (revisada em 2026-11-30, antes da 1ª publicação): 13 sobreposições
  em `DrawingHelper.DrawStringDropShadow` (os dois são prefixos `ref string text`; o deles só troca "(UNDER
  CONSTRUCTION)" pela forma normal, via `GetText`, e o nosso só reordena "X Planeta"/"X Lua": textos diferentes, a
  ordem não importa) e 1 em `TextResolver.GetText` (o deles troca "Docked at X" de uma nave no estaleiro pelo texto
  dele). O nosso postfix de `GetText` passou a ter `Priority.High`, para rodar antes e não escrever por cima do dele.
  Marcadas como compatíveis no diálogo de publicar.
- [x] **0.1.8 publicada** (2026-12-04, assinada; manifestos e `hooks.json` instalados iguais aos do repositório, o launcher não gravou claim nova para os construtores de `EmpireMessage`): Congelado, Vulcânico Sulfuroso, "(Planeta Congelado)" nas mensagens, Política de População, Crescimento. Falta ver no log uma linha "Orb type: in text" quando sair uma mensagem com tipo de planeta.
- [x] **Anotado pelo Leandro (2026-12-04), publicado na 0.1.8:**
  - "Frozen Ice" virou **"Congelado"** (era "Gelo Congelado", redundante; o `OrbTypeDescription.json` já dizia
    "Planeta Congelado"), e "Sulphur Volcanic" virou **"Vulcânico Sulfuroso"** (era "Vulcânica de Enxofre", feminino,
    fora do par com "Planeta Vulcânico Sulfuroso"). Junto: "Desenvolvimento Harmonioso de Mundos Congelados",
    "...de Pradarias" (era "de Campos", fora do nome do tipo) e "...Carbonáceo" (era "Harmônico"); "mundos
    congelados" no Terálio e nos Attarions; Zenox e Naxxilianos em `Race.json`.
  - A ordem "(X planeta)": o jogo monta o tipo + a palavra "planeta" em minúscula no código da mensagem (os corpos
    dos métodos do jogo não podem ser lidos, só vistos rodando). `OrbNames` agora tem um postfix nos construtores de
    `EmpireMessage` que troca "<tipo> planeta/lua" (tipos que o jogo conhece, já traduzidos) pelo texto completo do
    `OrbTypeDescription.json`: "(Congelado planeta)" -> "(Planeta Congelado)". Vale para toda mensagem nova; as já
    criadas ficam como foram escritas. Falta conferir no jogo ("Orb type: in text" no log) e, antes de publicar,
    ver se o launcher pede claim nova para os construtores de `EmpireMessage`.
  - Título da janela de política de população: **"Política de População"**, sem o nome da colônia (já está
    selecionada; o jogo passa o nome e a frase sem `{0}` o ignora; o `check-text.ps1` aponta esse placeholder de
    propósito). Na janela de população, a coluna "Growth Rate" virou **"Crescimento"** ("Taxa de Crescimento"
    encostava no "Qtd." ao lado).
- [x] **0.1.9 publicada** (2026-12-05, assinada, junto com o Overview 0.9.2-beta; manifestos e `hooks.json` instalados iguais aos do repositório, só as quebras de linha no `mod.json`): "[DISABLED]", "destroyed" e "damaged" de volta (chaves com a caixa errada desde a 0.0.7; o `merge-overrides.ps1` agora compara com caixa), fatores de diplomacia da pesquisa de idioma e a penalidade dos Haakonish (`Drawn.pt-BR.txt`), doenças, cascos Hive, gabinetes de governo, aviso de guerra dos Haakonish, Undermine como "Enfraquecer", tipo do planeta selecionado com o substantivo na frente. Ficou para depois: o ordinal em inglês no nome das tropas ("1st Brigada de Tropas de Choque").
- [x] **0.1.10 publicada** (2026-12-08, assinada, junto com o Overview 0.10.0-beta; manifestos e `hooks.json` instalados iguais aos do repositório): fatores de diplomacia deixados por eventos traduzidos como desenhados (34 textos em `Drawn.pt-BR.txt`, também em saves antigos); Destroyer mantido em inglês nas pesquisas "Destroyers Aprimorados"/"Destroyers Interestelares" e num evento dos Ikkuro (em `textdataours`).
- [x] **0.1.11 publicada** (2026-12-10, assinada, junto com o Overview 0.10.1-beta; `mod.json` e `dw2modlauncher.json` instalados iguais aos do repositório; no `hooks.json` a claim do `DrawStringDropShadow` com o Settings Keeper foi remarcada, hash novo do lado dele, e trazida de volta): local das ruínas traduzido (`RuinLocations.json`, 47 frases; o log mostrou 23 trocadas num save carregado), "Fundador de Mundos", "Passag.".
- [x] **0.2.0 publicada** (2026-12-12, assinada; `mod.json`, `dw2modlauncher.json` e `hooks.json` instalados iguais aos do repositório): o tipo de planeta com o substantivo na frente também nas mensagens (as de ruínas, colônia, posto avançado, mundo independente e colônia perdida não passavam pelos construtores; agora também `EmpireMessageList.AddSafely` e `Empire.SendMessageToEmpire`), 43 nomes procurados por eventos traduzidos só nas mensagens (`FacilityNames.json`, `inMessages`), "Fugir daqui". Falta ver no log uma linha "Orb type: in text" quando sair uma dessas mensagens.
- [x] **0.3.0 publicada** (2026-12-18, assinada, junto com o UI Themes 0.10.0; `mod.json`, `dw2modlauncher.json` e `hooks.json` instalados iguais aos do repositório): o conteúdo das DLCs (cerca de 1.000 textos em `text\data\ours\*.dlc.json`, 4 artigos da Galactopédia, 26 passos de tour, tours do Shadow Rising comparados linha a linha), "Psíquico", e rótulos curtos vistos no jogo pelo Leandro: "Distância da Seleção ou Capital", LB/RB e LS/RS nos botões do controle, "Comp."/"Vend." nos títulos dos painéis de comércio (as mesmas chaves `Buy`/`Sell` servem ao painel pequeno, onde COMPRAR/VENDER se sobrepunham, e ao grande) e "Tudo" na chave genérica `All` (cortava no botão de comprar/vender tudo; avisar se ficar estranho em outro lugar). Falta ver no log a linha "Tour [Basic Tour]: N texts translated" com o Shadow Rising.
- [x] **0.4.0 publicada** (2026-12-21, assinada, junto com o Overview 0.11.0-beta; `hooks.json` instalado igual ao do repositório; o launcher regravou o `mod.json` com CRLF e trocou a ordem das chaves do `dw2modlauncher.json`, trazida de volta): o mod declara `"language": "pt-BR"` e traz `translations/pt-BR/` (o launcher inteiro, o texto e as configurações do Settings Keeper e do Music Box; enviado também como PR lucky-wolf/DW2-Mod-Launcher#118), recursos ordenados sem acento, Grandes Diretrizes dos Atuuk em jogos salvos, o hook de `SendMessageToEmpire` na sobrecarga certa (falhava desde 0.2.0) e "Taxa de Constr. de Caças".
- [x] **0.4.1 publicada** (2026-12-21, assinada, junto com o UI Themes 0.11.0; `mod.json`, `dw2modlauncher.json` e `hooks.json` instalados iguais aos do repositório): o `Init` não toca mais no `Galaxy` (dicas e dados "no início" passaram para o primeiro `DWGame.Update`, `Late.cs`). Ler `Galaxy.HintText` na thread do launcher rodava o `Galaxy..cctor` → `LoadStaticBaseData` enquanto a thread principal montava os mods da Workshop, e o `GetOrAdd` do jogo montava os mesmos mods duas vezes ("already exists", bundles perdidos ao acaso). Achado com `mount-diag\` na raiz; issue lucky-wolf/DW2-Mod-Launcher#117 fechada com a causa. Primeira sessão pelo launcher limpa: 26/26 bundles.
- [x] **0.5.0 publicada** (2026-12-21, assinada, junto com o UI Themes 0.12.0 e o Overview 0.12.0-beta; `mod.json`, `dw2modlauncher.json` e `hooks.json` instalados iguais aos do repositório): textos do Refreshed Galaxy and Overlays (`src/ModTexts.cs`, troca literais em inglês nos métodos do outro mod): "+36" no lugar de "+36 more", a dica com os projetos e a fila de construção de uma estação. Aprovado no jogo.
- [x] **0.6.0 publicada** (2026-12-22, assinada, junto com o UI Themes 0.13.0; `mod.json`, `dw2modlauncher.json` e
  `hooks.json` instalados iguais aos do repositório): janela do Refreshed Comms
  (`src/ModTexts.cs`) e telas de opções do Refreshed Comms e de mais oito mods Refreshed (`translations/pt-BR/<mod>/`).
  `tools/check-packs.mjs` recebe o `en.json` do launcher e a pasta da Workshop, e acha cada mod pelo `displayName`.
  Também os textos do Refreshed Galaxy and Overlays no jogo (`src/GalaxyTexts.cs`): janelas de exibição do mapa e de
  símbolos, combustível, alcances, tempestades. "Instamos" virou
  "insistimos" ou "pedimos" (ofertas de comércio e dos piratas, sete missões dos Shakturi).
- [x] **0.7.0 publicada** (2026-12-22, assinada, junto com o UI Themes 0.14.0 e a Cinematic Cam 0.1.0; manifestos instalados iguais aos do
  repositório): opções da UI Themes, do Empire Overview e da Cinematic Cam no launcher, posição do Comms, rótulos curtos.
- [ ] **Falas do Refreshed Comms (protótipo local):** `src/CommsLines.cs` e `src/CommsFill.cs` só agem se houver arquivos em
  `data\Logs\DW2PtBr\comms`. As falas traduzidas (generic, human, os seis comandantes
  humanos, os quatro pacotes de piratas e a democracia) ficam em `comms\`, fora do git e do mod publicado, até o
  autor responder: https://github.com/salemonz/DW2-Refreshed/issues/3
- [ ] **Painel do planeta selecionado (2026-12-05, instalado, falta conferir no jogo):** a linha do tipo saía "Floresta
  Lua" (Ehewosser). O `SelectionPanel.RenderOrb` não usa o `ResolveOrbTypeDescription` nem desenha pelo
  `DrawingHelper`: a linha deve ser um hotspot (abre a Galactopédia) desenhado por `SelectionPanel.DrawTextWithHotspot`, e o
  `DWControl` tem os seus `DrawText`/`DrawTextLeftRight`/`DrawTextLeftCenterRight`/`DrawTextSpaced` (métodos de
  instância). `OrbNames` agora tem prefixos neles, pelos nomes dos parâmetros de texto (o do hotspot também corrige o
  texto da dica), com o mesmo `FixDrawn` do `DrawingHelper`: "Desconhecida", a tabela do `OrbTypeDescription.json` e,
  para tipo fora da tabela, o substantivo na frente (antes o `DrawingHelper` só usava a tabela). O log diz "control
  text methods watched" (esperado 11) e "Orb type: hotspot [...]" / "control [...]" quando corrige. Conferir um
  planeta e uma lua no painel; antes de publicar, ver se o launcher pede claim nova (Settings Keeper ou outro mod
  nesses métodos).
- [ ] **Frases de localização das ruínas — feito em 2026-12-10, falta conferir no jogo.** Exemplo visto: "O
  levantamento orbital indica que as ruínas lie in the midst of a vast rocky plain..." (montagem: `Surveying from orbit
  indicates that` + `the ruins` + frase). São 47 frases, em `text/RuinLocations.json`; `RuinLocations.cs` troca nos
  `OrbType.RuinLocationDescriptions` e, nas ruínas já criadas, procura a frase dentro de `PlanetaryFacility.Description`
  (volta ao inglês antes de salvar). O log diz "N ruin locations" na linha "Data translated". Mensagens já emitidas
  ficam como estavam. Nota original (2026-12-05): `OrbType.RuinLocationDescriptions` (85
  ocorrências, 45 frases: "lie deep in a dense forest", "sit on a rocky mountain outcrop") não são traduzidas. Servem
  às ruínas espalhadas ao acaso na criação da galáxia: `PlanetaryFacility.GenerateRuinDescription(Orb)` (corpo
  protegido) monta a descrição, guardada na ruína (`_Description`) e no save. Há a chave `Ruin Location Description`
  ("{0} at the {1} {2} {3} in the {4} system"), mas não se sabe se a frase entra nela. As ruínas de evento ("Ruínas
  da Cidade Ancestral Humana") não têm descrição. Falta ver no jogo a dica de uma ruína comum para saber a montagem;
  aí traduzir as 45 (no `RuinLocationDescriptions#i` do `OrbType` para galáxias novas e no desenho, como o
  `Drawn.pt-BR.txt`, para as já salvas). Levantamento da mesma data: `ComponentDefinition.Family` ("Rail Guns") ficou
  de fora, sem lugar conhecido na tela.
