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
  as 33 chaves que faltaram no log. `[Cça]`/`[Cç]` → `[Caça]` no gerador (`$fixes`). (2026-11-30) Instalada, não testada.
- [ ] Ordem "Continental Planeta" (tipo + "Planeta" montado no código).
- [ ] Nome da raça só na exibição ("Human" na população).
- [ ] Trocar `_Text` por um `FrozenDictionary` já mesclado no `Freeze` (sem custo por chamada) e manter o postfix só para o que faltar.
- [ ] Glossário de termos (revisão do Leandro).
- [ ] Completar as 630 chaves e revisar as que mudaram em inglês desde o snapshot dele (`reference\upstream\GameText.en.txt`).
- [ ] XMLs por id: componentes, pesquisas, eventos, raças, governos, instalações, recursos.
- [ ] Galactopédia, diálogos, tour, dicas.
- [ ] Overview em pt-BR (idioma do launcher: chave `Language` nas opções).
- [ ] README em inglês, `mod.json` final, repo no GitHub, Workshop.
