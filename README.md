# Ragnarok IDV

[Instalador e guia](https://jwiliams951.github.io/ZephyRO-Amigos/) · Protótipo Windows x64. Jogo não Steam. Repositório histórico ZephyRO-Amigos.

## Anfitrião

1. Na pasta original, execute Instalar anfitriao.cmd uma vez. A Steam precisa fechar para o instalador fazer backup e registrar o atalho no perfil atual. O caminho do cliente fica em %LOCALAPPDATA%\RagnarokIDV\host.txt.
2. Inicie o servidor pelo gerenciador caso esteja desligado. Mantenha os serviços em 127.0.0.1. Não abra portas no roteador. O MariaDB fica fora da ponte.
3. Com a Steam conectada, execute 2 - Steam.cmd e informe os SteamIDs de amigos autorizados separados por espaço. Mantenha a janela aberta. Para jogar neste PC, clique em Jogar na biblioteca.
4. Edite o conteúdo em local\ZephyRO Client. Os convidados recebem as mudanças quando reabrirem o launcher e informarem seu SteamID. Não edite o cliente durante uma transferência. Jogos abertos não serão interrompidos.

## Distribuição privada

A ponte usa Steamworks.NET, AppID 480 e canal 24109. Encaminha as portas locais 6900, 6121, 5121 e 8888. A atualização usa uma conexão separada com o mesmo amigo. A primeira execução pede autorização para baixar a DLL do Steamworks.NET e valida o SHA-256. Confira a identidade do anfitrião antes de aceitar conteúdo. Compartilhe apenas recursos autorizados.

O launcher compara SHA-256 dos arquivos a cada entrada. Transfere arquivos completos alterados, preserva savedata e move arquivos retirados sem alterações locais para nomes com sufixo .retirado. Inclui GRFs, DATA.INI, recursos em data, Skin, System, SystemEN, BGM, AI, AutoPlay, NavigationData, Encyclopedia, PowerSaver e PatchClient conforme a lista em Updates.cs. Não coloque arquivos pessoais nessas pastas. Contas, banco, logs, backups e configuração privada do servidor ficam fora. NPCs e regras do servidor dependem do recarregamento no servidor.

Binários e scripts web ficam vinculados aos hashes em Ponte/pins.json. Mudanças nesses arquivos exigem revisar os hashes e publicar novo instalador. O instalador é um executável independente sem assinatura. Uma interrupção pode exigir recomeçar o arquivo em curso. A ponte usa a API P2P legada e ainda precisa de teste entre contas diferentes. A tela de login foi confirmada pela Steam no anfitrião após salvar as opções no Setup.exe da GRAVITY. Quando falta savedata/OptionInfo.lua, o launcher oferece abrir o configurador original após conferir seu hash.

## Compilar com .NET 9

    dotnet publish Ponte -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

Para testar, use --sync-test com diretórios descartáveis de origem e destino ou --vdf-test com uma cópia de shortcuts.vdf. --setup-host recebe o caminho do cliente do anfitrião. --host recebe a lista de amigos pelo console. Veja Steamworks.NET-LICENSE.txt.


## Criar conta no launcher

No anfitrião, a janela de acesso aparece antes do jogo. Para convidados, aparece após a sincronização pela ponte. Preencha um nome simples sem sufixo, senha exclusiva, confirmação e sexo da conta. O launcher usa o cadastro nativo do servidor pela porta local 6900. A senha não é salva pelo launcher. Use uma senha exclusiva para o servidor privado, pois o administrador tem acesso ao banco do jogo. Aguarde 10 segundos entre cadastros. Depois da confirmação, abra o jogo e use o nome sem sufixo. A tela original exige digitar novamente as credenciais.

## Idioma na versão 0.4.0

O launcher oferece português brasileiro e inglês. Ctrl + Shift + L, com o jogo em foco, abre um diálogo próprio de Game Settings. A escolha fica em %LOCALAPPDATA%\RagnarokIDV\language.txt e vale na próxima abertura. O cliente nativo não foi modificado para inserir um botão.

O anfitrião distribui data/IDV/pt-BR.txt e data/IDV/en.txt pela sincronização privada. A tabela tem 4.023 entradas, das quais 3.460 foram adaptadas em português com tradução automática e revisão parcial. O launcher gera idv-language.grf a partir do server-config.grf original e da tabela selecionada, preservando os dados de conexão. Textos de imagens, NPCs, itens e respostas do servidor podem estar em outros idiomas. Use a versão mais recente do instalador em cada PC.
