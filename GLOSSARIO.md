# Glossário e guia de estilo

Vale para todo texto do mod: `text\GameText.pt-BR*.txt`, `text\data\**`, Galactopédia, dicas, tour, diálogos.
Os termos foram levantados no texto de isyuricunha (2026-11-30) e decididos com o Leandro.

## Estilo

- **Tratamento:** "você" / "seu, sua". "Vocês" só quando quem fala se dirige a um povo (alienígenas falando com o
  jogador). Nunca "tu".
- **Comandos, botões e itens de menu:** infinitivo, sem ponto final. "Construir Nave", "Propor Tratado".
- **Instruções ao jogador:** imperativo. "Clique com o botão direito…", "Selecione…".
- **"Note that…"** → "Observe que…".
- **Maiúsculas:** rótulos curtos, títulos e nomes de tela/recurso seguem o inglês do jogo (Title Case:
  "Estações de Pesquisa"); preposições e artigos em minúscula ("Taxa de Impostos"). Frases em caixa normal.
- **Pontuação:** a mesma do inglês no fim (sem ponto se o inglês não tem; "..." se tem). Vírgula antes de "e" só
  quando o português pede. Travessão "—" só onde o inglês usa.
- **Marcação e variáveis:** `{0}`, `{1}`…, `[HL]…[/HL]`, `[B]`, `[ULI]`, `[WARN]`, `\n` ficam iguais, na posição
  que a frase em português pedir. Nunca traduzir dentro das chaves.
- **Contagens sem plural no jogo:** "Rótulo: {0}" ("Frotas ociosas: {0}") em vez de "{0} frotas ociosas".
- **Espaço:** quando não cabe, abreviar com ponto, sempre do mesmo jeito (tabela abaixo); nunca cortar palavras
  de outro jeito.
- **Gênero desconhecido** (`{0}` pode ser "destroyer" ou "fragata", nome de facção, personagem): nunca "um(a)",
  "o(a)", "abandonado(a)". Reescrever com um substantivo que fixe o gênero ("uma nave abandonada ({0})",
  "a facção {0}", "o personagem {0}") ou com construção neutra ("{0}: abandonada" não; "Nave Abandonada: {0}" sim).
- **Conectivos:** "Alternatively" → "Como alternativa," / "Ou então,"; "Eventually" → "Com o tempo" (nunca
  "Alternativamente", "Eventualmente").
- **Gênero:** nave, estação, base, frota são femininos; cargueiro, porto, transporte, destroyer, encouraçado são
  masculinos. Ao trocar um termo, ajustar artigos e adjetivos ("Nenhuma Nave-Tanque está disponível").

## Termos

| Inglês | Português | Não usar |
|---|---|---|
| Fuel Tanker | Nave-Tanque (Pequena/Média/Grande) | Petroleiro, Navio-Tanque, Tanque de Combustível |
| Flag Ship | Nave-Almirante | Nave Capitânia, Nave Bandeira, Nave Capital |
| Capital Ship | Encouraçado | |
| Carrier | Porta-Naves | |
| Destroyer | Destroyer | Contratorpedeiro |
| Escort / Frigate / Cruiser | Escolta / Fragata / Cruzador | |
| Troop Transport | Transporte de Tropas | |
| Freighter (Small/Medium/Large) | Cargueiro (Pequeno/Médio/Grande) | Nave de Carga |
| Hauler (nomes de projeto: Light/Cargo/Super Hauler...) | Transportador | Cargueiro |
| Transport (nomes de projeto: Light/Medium/Bulk Transport) | Transporte | Transportador |
| Trader (Light Trader) | Mercador | Comerciante |
| Cargo Shuttle / Heavy Lifter | Nave de Carga / Nave de Carga Pesada | Lançadeira, Guindaste |
| Attack Shuttle (ZimZip, pesquisas) | Nave de Ataque | Lançadeira, Ônibus |
| Barge (Cargo/Fuel Barge) | Plataforma | Barcaça, Batelão |
| Spaceport | Porto Espacial (tamanhos: Porto Espacial (P)/(M)/(G)) | Espaçoporto, Porto Esp. |
| Static Energy (Used / Usage) | Energia Base / Consumo Base de Energia | Energia Estática Consumida |
| Full Length Beam | Feixe Contínuo | Feixe de Comprimento Total |
| Area Blast (Wave) | Explosão em Área | Onda de Explosão em Área |
| Trace Scanner (Trace Scan Power/Range) | Rastreador (Poder/Alcance do Rastreador) | Varredura de Rastro |
| Shadowport | Porto Sombrio | Shadowport |
| ShadowNet | ShadowNet (nome próprio) | |
| Colony Ship | Nave Colonial | Nave-Colônia, Nave de Colonização |
| Resort Base | Base de Lazer | Resort |
| Research Station / Mining Station / Monitoring Station | Estação de Pesquisa / de Mineração / de Monitoramento | |
| Defensive Base | Base Defensiva | Base Estelar |
| Design (de nave) | Projeto | Design |
| Research Project | Projeto de Pesquisa | |
| Retrofit | Modernizar / Modernização | Retrofit |
| Hull Upgrade | Atualização de Casco | |
| Hyperdrive | Hiperpropulsor | Hipermotor |
| Hyperjump | Hipersalto | Hiper salto, Hiperpulso |
| Targeting | Mira | Direcionamento, Pontaria, Miramento |
| Countermeasures | Contramedidas | |
| Armor / Shields | Blindagem / Escudos | Armadura (em naves) |
| Point Defense [PD] | Defesa de Ponto [DP] | |
| Component sizes [S]/[M]/[L]/[X]/[Ftr] | [P]/[M]/[G]/[X]/[Caça] | [Cça], [Cç] |
| Scrap (missão no porto) | Desmontar | Descartar, Sucatear |
| Scuttle (destruir a própria nave) | Autodestruir | Desmantelar, Destruir |
| Idle | Ocioso / Ociosa | Inativo (para naves e frotas) |
| Crash Research | Pesquisa Acelerada | Pesquisa de Naufrágio |
| War Weariness | Fadiga de Guerra | Desgaste de Guerra |
| Counter-Intelligence | Contra-Inteligência | |
| Overlay (mapa) | Sobreposição | Camada |
| Lone Pirate | Pirata Solitário | |
| Raid / Raiding / Raider | Incursão / Fazer Incursão / Incursor ("saque" só para o que se rouba: loot) | Saque, Saquear, Pilhar (como raid) |
| Privateering | Pirataria; o acordo (privateering agreement) = Contrato de Pirataria | Corso, Corsário, Pirataria Privada |
| Scanner | Scanner | Escâner |
| Core (posição na frota) | Núcleo ("naves do Núcleo") | Nuclear |
| Hive (piratas/colmeia) | Colmeia | Enxame (Swarm = Enxame é outra coisa) |
| Salvage | Recuperação / Recuperar | |
| Dock / Undock | Atracar / Desatracar | Acoplar |
| Approval / Happiness | Aprovação / Felicidade | |
| Development (colônia) | Desenvolvimento (abrev. Desenvolv.) | |
| Tax Rate | Impostos (rótulo) | |
| Ruins / Artifact / Wonder | Ruínas / Artefato / Maravilha | |
| Scenery | Paisagem (bônus de paisagem) | Cenário |
| Undermine (estratégia diplomática) | Enfraquecer | Minar (lê-se como mineração) |
| Pirate clans (Shadow Rising) | Último Remanescente (Last Remnant), Ceifadores Sombrios (Dark Reavers), Emboscadores (Ambushers), Livro Negro (Black Ledger), Incursores do Arquivo (Archive Raiders), Arquitetos, Novos Dominadores, Queima-Rápido (Fast-Burners), Come-Escudos (Shield-Eaters), Inquietos (Restless), Mãos Quentes (Hot Hands) | |
| Pirate leader titles | Arquipirata (Arch Pirate), Temível Pirata (Dread Pirate), Lorde Almirante (Lord Admiral) | Chefe Saqueador |
| Smugglers / Mercenaries / Raiders (tipos de pirata) | Contrabandistas / Mercenários / Incursores | |
| Anarchopolis | Anarcópolis | Anarchopolis |
| Criminal Network | Rede Criminal | Rede Criminosa |
| Trading Points | Pontos de Negociação | Pontos de Comércio |
| Equipamento de nave (Kaprikur Surefire BX-100...) | nome de marca e modelo em inglês | |
| Psionic | Psíquico | Psiónico |
| Créditos | "50.000cr", "[-20.000cr]" (ponto de milhar) | 50,000cr |

Nomes de raça (Human, Teekan…) ficam em inglês: o jogo usa o nome para achar arquivos.

## Abreviações

| Palavra | Abrev. | Exemplo |
|---|---|---|
| Manutenção | Manut. | Manut. de Naves e Bases |
| Construção | Constr. | Constr. de Naves Privadas |
| Velocidade | Veloc. | Veloc. Constr. de Naves |
| Crescimento | Cresc. | Cresc. Colonial |
| Pequeno / Médio / Grande (tamanho de porto espacial e cargueiro) | (P) / (M) / (G) | Porto Espacial (P), Cargueiro (M) (sem ponto; "Esp." não se usa mais) |
| Interceptação | Interc. | Cadência de Interc. |
| Automática | Auto. | Atualização Auto. de Casco |
| Desenvolvimento | Desenvolv. | |
| Transferência | Transf. | Taxa de Transf. de Combustível |
| Combustível | Combust. | Alcance de Transf. de Combust. |
