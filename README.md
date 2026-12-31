# subscription-tv

Assista em sequência aos vídeos recentes dos canais em que você é inscrito no YouTube.

Você escolhe o período (por exemplo, os últimos 7 dias) e a ordem, e o player passa sozinho para o próximo vídeo quando um termina. Também dá para pular, voltar ou escolher qualquer vídeo da fila.

Não precisa de login nem de chave de API: a lista de canais vem do Google Takeout e os vídeos vêm do feed RSS público de cada canal. O programa é um único executável, feito em .NET com Blazor, que abre no navegador do computador ou do celular.

## Instalação

Para compilar, você precisa do [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). O executável gerado não precisa do .NET instalado.

```sh
git clone https://github.com/imponateado/subscription-tv.git
cd subscription-tv
dotnet publish SubscriptionTv -c Release -o publish
```

O executável é o `publish/SubscriptionTv`. Ele funciona sozinho: copie para onde quiser e ignore os outros arquivos da pasta.

## Uso

### 1. Exporte suas inscrições

1. Acesse [takeout.google.com](https://takeout.google.com) e clique em **Desmarcar tudo**.
2. Marque só **YouTube e YouTube Music**. Em **Todos os dados do YouTube incluídos**, deixe marcado apenas **inscrições**.
3. Exporte, baixe o zip e procure o `subscriptions.csv` dentro da pasta do YouTube.

Quando se inscrever em canais novos, exporte de novo, substitua o CSV e reinicie o programa.

### 2. Rode

```sh
./publish/SubscriptionTv                              # usa o subscriptions.csv da pasta atual
./publish/SubscriptionTv caminho/para/subscriptions.csv
```

Abra <http://localhost:3000>, escolha os dias e a ordem e clique em **Carregar**.

### No celular

Com o celular no mesmo Wi-Fi, abra `http://<IP-do-computador>:3000`. No Linux, o comando `ip -4 addr` mostra o IP.

> [!WARNING]
> A página não tem senha, e qualquer pessoa na mesma rede consegue abri-la. Evite deixar o programa rodando em Wi-Fi público.

## Limitações

- O RSS do YouTube traz só os **15 vídeos mais recentes** de cada canal. Canais que publicam muito podem vir incompletos em períodos longos.
- Shorts e lives entram na fila normalmente.
- Canais que dão erro, como os que foram apagados, são ignorados e aparecem só no terminal.
- No celular, o navegador pode bloquear o início automático do próximo vídeo.
- A porta 3000 é fixa. Se ela já estiver em uso, o programa não abre.

## Desenvolvimento

Com o `subscriptions.csv` na raiz do repositório:

```sh
dotnet run --project SubscriptionTv     # abre em http://localhost:3000
dotnet test SubscriptionTv.Tests        # roda os testes
```