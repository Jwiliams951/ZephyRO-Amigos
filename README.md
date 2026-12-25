# ZephyRO Amigos

[Guia de teste](https://jwiliams951.github.io/ZephyRO-Amigos/) · Windows x64 · protótipo independente

ZephyPonte usa Steamworks.NET 2024.8.0 e o AppID de exemplo 480 para testes privados. Não inclui Spacewar, Ragnarok, credenciais ou o servidor. O AppID é compartilhado. Não use em produção. A DLL nativa é baixada com consentimento do repositório Steamworks.NET e conferida por SHA-256. Use uma pasta vazia.

## Teste com dois PCs

1. Ambos precisam ser amigos na Steam e estar online. Abra a ponte e troque os SteamIDs em privado.
2. No anfitrião, com o servidor previamente validado e iniciado, configure os endereços anunciados para 127.0.0.1. Restrinja os serviços ao loopback. Não abra portas no roteador. Escolha H e digite apenas IDs de amigos de confiança, separados por espaço.
3. No outro PC, feche qualquer servidor local, escolha J e informe o ID do anfitrião. O cliente precisa do server-config.grf gerado para 127.0.0.1. Deixe a ponte aberta.
4. Teste cadastro, seleção de personagem, entrada no mapa e reconexão. Um cliente de teste local confirmou cadastro, login, criação de personagem, seleção, entrada no mapa iz_int01, saída e reconexão. Falta confirmar o cliente gráfico e o tráfego real entre duas contas Steam. Ctrl+C encerra a ponte.

A ponte multiplexa TCP local nas portas 6900, 6121, 5121 e 8888 pelo canal P2P 24109. O host vê os jogadores como locais. Não permita funções administrativas baseadas apenas em IP. O banco 3311 fica fora da ponte. Limite de 64 conexões. A API P2P legada pode falhar entre redes.

## Compilação com SDK .NET 9

    dotnet publish Ponte -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

Use ZephyPonte.exe --test para testar TCP local, --check para conferir Steam online e AppID, ou --install para solicitar instalação do Spacewar na Steam. A inicialização local apresentou aviso IPC do Steam mesmo com a conta online. Falta teste entre dois PCs.

Consulte Steamworks.NET-LICENSE.txt e a [documentação da Valve](https://partner.steamgames.com/doc/sdk/api/example).

