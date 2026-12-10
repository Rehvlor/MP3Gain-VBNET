# MP3 Gain & Convert — baseado no MP3Gain GUI 1.3.4, conversão VB6 → VB.NET (Visual Studio 2026)

O programa se chama **MP3 Gain & Convert** (título da janela, ícone da bandeja, "Sobre" e propriedades do executável).
O executável é o `MP3GainConvert.exe`; as configurações continuam no mesmo lugar do registro, para não perder as atuais.

Conversão completa do projeto `MP3Gain.vbp` (VB6) para **VB.NET Windows Forms, .NET 10**.
O Visual Studio 2026 não abre mais projetos VB6 (por isso o erro *"Esperado '<' mas encontrado 'Type'"* no `UpgradeLog.htm`),
então o código foi convertido manualmente, procedimento por procedimento.

## Instalação (usuário)

1. Baixe o **`MP3GainConvert-Setup-x.y.z.exe`** (instalador assinado) em
   https://github.com/Rehvlor/MP3Gain-VBNET/releases e rode-o. Por padrão ele instala só para o usuário
   (sem pedir administrador); na primeira tela dá para instalar para todos. Precisa do **.NET 10 Desktop Runtime**
   (o instalador avisa e abre a página de download se faltar).
2. **O ffmpeg não vem junto** (é usado para converter): baixe-o (https://ffmpeg.org/download.html, versões para Windows)
   e coloque o `ffmpeg.exe` **direto na pasta do programa** (ao lado do `MP3GainConvert.exe`) ou em `ffmpeg\bin\` dentro dela.
   Assim ele é encontrado automaticamente, sem precisar apontar pelo botão "ffmpeg...". O desinstalador não apaga o ffmpeg.

**Atualizações:** ao abrir, o programa verifica se há uma versão nova nas releases públicas e pergunta se quer atualizar;
"Sim" baixa o instalador, **confere a assinatura digital** (assinatura inválida: não instala; sem assinatura: pergunta),
instala em silêncio por cima da pasta atual (o ffmpeg e as configurações são mantidos) e abre o programa de novo.
Também em *Ajuda → Verificar atualizações...*.

## Gerar uma versão (release)

`.\build-release.ps1` publica o programa e gera `dist\MP3GainConvert-Setup-<versão>.exe` com o Inno Setup 6
(`installer\MP3GainConvert.iss`; a versão vem do `MP3Gain.vbproj`). Para **assinar**, configure antes o certificado de
assinatura de código: `$env:MP3GAIN_SIGN_THUMBPRINT` (certificado no repositório do Windows) ou `$env:MP3GAIN_SIGN_PFX`
e `$env:MP3GAIN_SIGN_PFX_PASSWORD`; o `MP3GainConvert.exe`, a DLL, o instalador e o desinstalador são assinados
(SHA-256, carimbo de tempo) e as assinaturas são conferidas. Publique o instalador numa release `vX.Y.Z` do repositório
**Rehvlor/MP3Gain-VBNET** (é dele que o atualizador lê). O jeito normal é pelo GitHub Actions: `git tag vX.Y.Z` + `git push origin vX.Y.Z` compila, assina pela SignPath e publica a release (`.github/workflows/release.yml`).

## Como abrir e rodar (desenvolvimento)

1. Abra `MP3Gain.slnx` (ou `MP3Gain.sln`) no Visual Studio 2026.
2. O **`mp3gain.exe`** (back end de linha de comando), o idioma `Portugues (Brasil).mp3gain.ini` e a ajuda `MP3Gain.chm`
   já estão em `MP3Gain\BackEnd\`. Tudo o que estiver em `BackEnd` é copiado ao lado do `MP3GainConvert.exe` na compilação.
3. F5.

O alvo é `net10.0-windows`. Se preferir outra versão, troque `<TargetFramework>` no `MP3Gain.vbproj`
(`net8.0-windows` também funciona; o código usa recursos do .NET 6 ou superior).

## Estrutura

| VB6 | VB.NET |
|---|---|
| `frmMain.frm` (6.100 linhas) | `frmMain.vb` (estado, start-up, menus, barra de ferramentas, eventos) + `frmMain.Files.vb` (lista de arquivos) + `frmMain.Processing.vb` (análise e ganho) + `frmMain.Designer.vb` |
| 12 diálogos `frm*.frm` | `frm*.vb` + `frm*.Designer.vb` (editáveis no designer do VS) |
| `Mp3Info.cls` | `Mp3Info.vb` |
| `basCommandOutput.bas` (CreatePipe/CreateProcess) | `basCommandOutput.vb` (`System.Diagnostics.Process`) |
| `basLocalizer.bas` (GetPrivateProfileSection) | `basLocalizer.vb` (leitor de INI próprio, mesmos arquivos `*.mp3gain.ini`) |
| `basSaveAnalysis.bas` (`Write #`/`Input #`) | `basSaveAnalysis.vb` (mesmo formato `.m3g`, arquivos antigos continuam abrindo) |
| `basCommDialog.bas`, `Get Directory Dialog.bas` | `OpenFileDialog`, `SaveFileDialog`, `FolderBrowserDialog` |
| `basSysTray.bas` + `frmSysTray.frm` | componente `NotifyIcon` |
| `basUnicodeFileFind.bas`, `basFixUnicodeFileName.bas` | `DirectoryInfo` + `basNative.vb` (nome curto 8.3 e correção do nome após o mp3gain) |
| `HandleError.bas` (`On Error GoTo` / `Erl`) | `basHandleError.vb` + `Try/Catch` |
| MSCOMCTL: Toolbar, ListView, StatusBar, Slider, ProgressBar, ImageList | `ToolStrip` (com `ToolStripSplitButton`), `ListView`, `StatusStrip`, `TrackBar`, `ProgressBar` |
| Imagens dos `.frx` / ícone do `.RES` | `Resources\*.gif`, `Resources\main.ico` (recursos embutidos) |

Os nomes dos controles e menus são os mesmos do VB6, então os arquivos de tradução `*.mp3gain.ini` continuam funcionando.

## O que foi mantido igual

- Toda a lógica de análise de faixa/álbum, ganho de faixa/álbum/constante, "max no-clip", desfazer e remover tags,
  com as mesmas linhas de comando para o `mp3gain.exe`.
- Configurações no mesmo lugar do registro (`HKCU\Software\VB and VBA Program Settings\MP3GainAnalysis\StartUp`),
  inclusive tamanhos em twips — as preferências da versão VB6 são aproveitadas.
- Logs (erros, alterações, análise), idiomas, avisos, "sempre no topo", minimizar para a bandeja, arrastar e soltar,
  linha de comando, salvar/carregar análise.

## Diferenças em relação ao VB6

- **Unicode:** a parte "ANSI / Windows 9x" foi removida (o .NET é sempre Unicode). Para o back end continua sendo passado o nome curto 8.3, como no original.
- **Ordenação:** clique no título de uma coluna para ordenar a lista por ela em ordem **crescente**; clique de novo na mesma
  coluna para **decrescente** (e assim por diante). Uma seta no título mostra a coluna e o sentido (▲ crescente, ▼ decrescente).
  Colunas numéricas são ordenadas como números (o VB6 fazia isso preenchendo o texto com zeros); **#** ordena pelo número de cada arquivo
  (a ordem em que foram adicionados) e **Progresso** pela porcentagem. Com uma coluna de texto ou **#**, os arquivos adicionados depois
  entram no lugar certo; a lista é reordenada ao fim de cada inclusão, não a cada arquivo — mais rápido com pastas grandes.
- **Hiperlinks:** viraram `LinkLabel` (o VB6 usava um truque com Drag/Drop).
- **Layout:** a janela principal usa `Dock`/`Anchor` em vez do cálculo manual no `Form_Resize`.
- **Fechar durante um processamento:** o programa espera o trabalho em andamento terminar/cancelar antes de fechar (no VB6 o `Unload Me` podia acontecer no meio do laço).
- **Incluir arquivos** (menu, arrastar, linha de comando) agora pode ser cancelado com o botão Cancelar.
- Pequenos bugs corrigidos: filtro `*.mp3;*.m4a;*.mp4` ao incluir pasta sem subpastas, `cErrWatch.TabIndex` no lugar de `.Text`, separador decimal após trocar de idioma, falha ao iniciar o back end tratada como erro.
- **Vários arquivos ao mesmo tempo:** ao lado do volume alvo, na janela principal, o campo "Files at the same time"
  define quantos `mp3gain.exe` rodam em paralelo (1 por núcleo; mínimo 1, máximo = número de núcleos lógicos do processador;
  padrão = todos os núcleos; salvo no registro como `ParallelJobs`). Pode ser mudado durante o processamento: os próximos
  arquivos seguem o novo valor. Vale para análise de faixa, ganho de faixa/álbum/constante, "max no-clip", desfazer e remover tags.
  Na análise de álbum com "cada pasta é um álbum", cada pasta roda em um processo próprio e várias pastas são analisadas ao
  mesmo tempo; com a lista inteira como um álbum, continua sendo um processo só (o `mp3gain.exe` precisa ver todos os arquivos juntos).
  Use 1 para o comportamento antigo (um arquivo por vez).
- **Progresso na lista:** a barra "File progress" saiu; cada arquivo em processamento mostra uma barra de progresso verde no
  fundo da sua própria linha. Embaixo ficou só a barra de progresso geral. Com "Do not show file progress" ligado, a linha
  fica destacada (sem a porcentagem), indicando que o arquivo está sendo processado.
- **Tudo em paralelo:** o número em "Arquivos simultâneos" (máximo = número de threads lógicas do processador) vale
  para todo o trabalho com arquivos, com a barra de progresso total acompanhando:
  busca nas pastas e subpastas, abertura e leitura das propriedades/tags ao incluir, análise e ganho (`mp3gain.exe`),
  medição e conversão (`ffmpeg`), leitura do formato antes de converter, cópia dos arquivos que já estão na qualidade,
  troca/movimentação do arquivo convertido, e salvar/carregar análise (`.m3g`). Só fica na thread da tela o que mexe
  na janela (a lista, as perguntas, a Lixeira). Exceção inevitável: a análise de álbum com a lista inteira como um
  álbum é um único `mp3gain.exe`, porque ele precisa ver todos os arquivos juntos.
- **Abertura rápida dos arquivos:** ao incluir arquivos ou pastas, a leitura usa todas as threads do processador
  (abrir um arquivo é trabalho curto, que espera mais o disco do que a CPU). A busca nas pastas já traz, numa única
  listagem por pasta, o nome curto (8.3) e os atributos de cada arquivo; de cada arquivo só é lido o necessário
  (o começo do áudio e os textos da tag ID3v2 — a capa do álbum é pulada sem ser lida). Os arquivos são lidos na
  ordem da lista (arquivos vizinhos no disco são lidos juntos), as linhas entram na lista em lotes, já preenchidas,
  e a lista é redesenhada no máximo uma vez por segundo enquanto os arquivos entram (redesenhá-la é lento).
- **Incluir arquivos não analisa nada:** ao adicionar arquivos, pastas, listas `.m3u` ou arrastar para a lista, os
  arquivos entram na lista na hora e só o **estado atual** de cada arquivo é lido, direto do arquivo (vários ao mesmo
  tempo, sem rodar o `mp3gain.exe`): formato, taxa de bits e os valores de volume já gravados nas tags
  (APEv2 do mp3gain nos MP3; Vorbis comments no FLAC/OGG/Opus; tags do M4A/WMA). A análise só acontece no **Iniciar**
  (ou pelo botão Análise).
- **Formatos aceitos na lista:** MP3, AAC (`.aac`), M4A, Opus, OGG, WMA, FLAC e WAV. O `mp3gain.exe` só altera MP3
  (e M4A com aacgain); com só "Aplicar Ganho" marcado, os outros formatos são ignorados (a barra de status avisa).
- **Vídeos:** arquivos de vídeo (`.mp4`, `.mkv`, `.avi`, `.mov`, `.webm`, `.wmv`, `.flv`, `.mpg`, `.ts`, `.3gp`...) entram na
  lista (coluna Formato: `Vídeo (MKV)`), assim como um arquivo com extensão de áudio que tem uma faixa de vídeo dentro.
  Ao **converter**, só o áudio é extraído para um arquivo novo no formato escolhido, ao lado do vídeo (ou em "New folder");
  o **vídeo original nunca é alterado, renomeado nem removido** ("Limpar nomes" não mexe nele; as funções do mp3gain o ignoram).
- **Ordem das colunas:** **#** (número que o arquivo recebe ao entrar na lista: 1, 2, 3…; ele fica com o arquivo quando a lista é
  ordenada por outra coluna, arquivos removidos deixam o número vago, e a numeração volta a 1 quando a lista fica vazia), **Progresso**, **Arquivo**, **Caminho**, Formato, Taxa de bits, Amostragem e depois
  as colunas de volume/ganho do VB6. Em "Opções → Exibição do Nome de Arquivo", "Mostrar Caminho\Arquivo" usa uma coluna
  só no lugar de Arquivo + Caminho, e "Mostrar apenas Arquivo" esconde o Caminho.
- **Colunas Formato, Taxa de bits e Progresso:** a lista mostra o formato (ex.: `MP3 CBR`,
  `MP3 VBR`, `FLAC 24-bit`, `Opus`) e a taxa de bits (média, no VBR), lidos do cabeçalho do arquivo, e uma barra de progresso de cada
  arquivo enquanto ele é analisado, convertido ou recebe o ganho. A lista rola sozinha para mostrar o arquivo mais abaixo que está sendo processado. Depois da conversão, Formato e Taxa de bits são atualizados.
- **Iniciar, ganho e conversão (reencode com ffmpeg):** na barra de ferramentas, o botão de Ganho agora só
  **escolhe** o ganho (Faixa, Álbum ou Constante); quem processa é o botão **Start** (ícone novo, no padrão dos outros).
  O **Start** fica desligado quando as duas caixas estão desmarcadas. Ao lado dele, duas caixas: **Apply Gain** (o ganho escolhido, pelo `mp3gain.exe`, sem perda) e **Convert**.
  Com as duas marcadas, cada arquivo é convertido, analisado e recebe o ganho logo em seguida (vários arquivos ao
  mesmo tempo, conforme "Arquivos simultâneos"); no ganho de álbum, o álbum recebe o ganho assim que o último arquivo
  dele é convertido. Ao terminar tudo, a lista volta ao início.
  Os itens de ganho do menu *Modificar o Ganho* e do clique direito continuam aplicando o ganho na hora, como antes.
  Logo abaixo do quadro do volume, um quadro no mesmo estilo tem as configurações da conversão: **formato de saída**
  (MP3, AAC, M4A, Opus, OGG, WMA, FLAC ou WAV) e a qualidade de cada um (MP3: CBR 32–320 kbps ou VBR V0–V9; AAC/M4A: 64–320 kbps;
  Opus: 32–256 kbps; OGG: q0–q10; WMA: 64–192 kbps; FLAC: compressão 0–8, mantendo 16/24 bits da origem; WAV: PCM 16/24 bits ou 32 bits float),
  "New folder" com o campo da pasta e o botão "..." (desmarcado, o original é substituído — só depois que a conversão
  terminar bem) e o botão "ffmpeg..." para escolher o `ffmpeg.exe` (se não escolhido, ele é procurado na pasta
  `ffmpeg` do programa — `ffmpeg\bin\ffmpeg.exe` ou `ffmpeg\ffmpeg.exe` —, depois ao lado do `MP3GainConvert.exe` e por fim no PATH).
  Arquivos que **já estão** na qualidade escolhida não são convertidos de novo (MP3 CBR com a mesma taxa, ou MP3 VBR
  com o mesmo nível V — reconhecido pela tag `MP3GAINCONVERT` que o programa grava em cada arquivo convertido, ou pela
  qualidade do cabeçalho LAME); com "New folder" eles são só copiados para a pasta. O ganho também não mexe em arquivos
  que já estão no volume pedido (ajuda de 0 dB), como no MP3Gain original.
  Quando o formato muda a extensão (ex.: `musica.flac` → `musica.opus`) e "New folder" está desmarcado, o arquivo novo é
  salvo ao lado do original, o original vai para a **Lixeira** e a linha da lista passa a mostrar o arquivo novo.
  **"Limpar nomes"** (desmarcado por padrão; ao marcar, o programa explica o que a opção faz, avisa do risco em pastas do sistema e pede confirmação; no quadro do volume, ao lado de "Rolagem automática" e "Remover concluídos da lista"): ao clicar em **Iniciar** com "Convert"
  marcado, **antes de converter** os arquivos e as **pastas** onde eles estão são renomeados (o ffmpeg não aceita todo
  caractere), e as linhas da lista passam a mostrar os nomes novos. A regra:
  - **sem caracteres especiais:** ficam letras, números, espaços e `- _ . , ' ( ) [ ] &`; símbolos e emojis saem,
    `【 】` vira `( )`, letras de largura total viram normais;
  - **outro idioma que não inglês, português, espanhol ou francês** (japonês, chinês, coreano, russo, alemão...) é
    **traduzido para o inglês**: `日本の歌 ★\夜に駆ける 【MV】.mp3` → `Japanese songs\Racing into the Night (Music Video).mp3`;
  - **só letras do inglês:** acentos e letras especiais viram o equivalente — `Canção ♪ Álbum\Señorita Ñandú ♥.mp3` →
    `Cancao Album\Senorita Nandu.mp3` (ç → c, ã → a, ñ → n, ß → ss, æ → ae, ø → o).
  A tradução usa o Google Tradutor e, quando ele recusa (o uso gratuito tem limite), o MyMemory: **os nomes são enviados
  a esses serviços**. Sem tradução (sem internet, os dois recusando), outros alfabetos são escritos com letras do inglês
  pela biblioteca ICU do Windows (`夜に駆ける` → `yeni qukeru`, `Кино` → `Kino`); nome só de símbolos vira `Untitled`.
  **Nunca são renomeadas** a raiz do disco, as pastas do Windows e do usuário (`C:\Users\nome`, Músicas, Documentos,
  Área de Trabalho, Downloads, OneDrive, Arquivos de Programas...), a pasta do programa, a do ffmpeg e a pasta de saída,
  nem as pastas acima delas; as subpastas delas, sim.
  **Nenhum arquivo ou pasta é substituído** ao renomear ou converter: se o nome já existe na pasta (ou outro arquivo da
  mesma execução vai usá-lo), entra um número depois do nome — `Senorita.mp3` existe → `Senorita (2).mp3`, depois
  `Senorita (3).mp3`...; pasta `Cancao` existe → `Cancao (2)`. Vale também para a pasta de saída ("New folder") e para
  a conversão que muda a extensão (`Track.wav` → `Track (2).mp3` se `Track.mp3` já existe). Só o próprio arquivo é
  substituído pela versão convertida (mesmo formato, sem "New folder").
  O que não puder ser renomeado (em uso, sem permissão) vai para o log de erros e é convertido com o nome que tem.
  As renomeações ficam no log de alterações. Atenção: um nome curto em ASCII pode ter o idioma detectado errado e acabar traduzido.
  Saída MP3: o ganho é aplicado depois pelo `mp3gain.exe`, como antes. Outros formatos: cada arquivo é medido pelo ffmpeg
  (filtro `replaygain`, referência de 89 dB como o mp3gain; o ganho de álbum é a média de energia das faixas, ponderada pela duração)
  e o ganho é aplicado durante a codificação (filtro `volume`).
  Tags e capa são mantidas (capa só em MP3, M4A e FLAC); as tags ReplayGain/MP3Gain antigas são removidas. A conversão perde qualidade e não pode ser desfeita.
- **Barra de status:** texto de status, tempo restante, "Faltam X arquivos", total de arquivos na lista e a porcentagem,
  cada um num campo próprio. Com a janela minimizada, o título mostra a porcentagem (`MP3 Gain... 45%`).
- **Remover concluídos da lista:** na conversão, cada arquivo sai da lista assim que todas as etapas dele terminam sem erro
  (no ganho de álbum, os arquivos do álbum saem juntos).
- A ajuda contextual por F1 (`HelpContextID`) não foi portada; o menu Ajuda → Conteúdo abre o `.chm`.

## Aparência (Material Design 3 / Direct2D)

- Toda a interface é desenhada com Direct2D/DirectWrite (pacote NuGet `Vortice.Direct2D1`), no estilo Material Design 3: cantos arredondados, efeito "ripple" no clique, transições suaves de hover/foco/seleção, barras de progresso animadas e ícones vetoriais.
- O código fica em `MP3Gain\Theming\` (`M3Gfx`, `M3Anim`, `M3Skin`, `M3Theme`, `M3Controls`, `M3Fields`, `M3ToolStripRenderer`, `M3Form`). Os formulários herdam de `M3Form` e usam os controles `M3*` no lugar dos padrão.
- **Opções → Aparência e Skins...** abre o editor de skins: 16 skins internas (8 cores) (claras e escuras), criação de skins novas, geração de paleta a partir de uma cor, edição das 30 cores, cantos, fonte, tamanho e velocidade das animações, com pré-visualização ao vivo. **Opções → Modo Escuro** alterna entre a versão clara e escura da skin atual.
- As skins do usuário ficam em `%APPDATA%\MP3GainConvert\Skins` como arquivos `.m3skin` (JSON), que podem ser importados/exportados. A skin escolhida fica no registro (`StartUp\Skin`).
- Ícones: Material Symbols (Google), licença Apache 2.0 — https://github.com/google/material-design-icons
## Atenção

O código foi convertido e revisado sem acesso a um compilador .NET. Se o Visual Studio apontar algum erro
de compilação, ele deve ser pontual (uma linha); me envie a mensagem que eu corrijo.

Licença: LGPL 2.1, como o original (`lgpl.txt`).
