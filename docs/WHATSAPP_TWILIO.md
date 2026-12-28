# Confirmação de reservas pelo WhatsApp (Twilio)

O envio ativo da confirmação (worker `ConfirmacaoReservaWorker`) usa **só o Twilio**. A Evolution API foi removida.
Os links `wa.me` do fluxo do cliente (`/api/reservas/.../whatsapp`) não mudam: não dependem de provedor.

## Variáveis de ambiente (Railway)

| Variável | Descrição |
|---|---|
| `Twilio__AccountSid` | Account SID (`AC...`) |
| `Twilio__AuthToken` | Auth Token (segredo) |
| `Twilio__From` | Número remetente do WhatsApp em E.164, ex.: `+5561999999999` |
| `Twilio__MessagingServiceSid` | Opcional. Se informado, é usado no lugar de `From` |
| `Twilio__ContentSidConfirmacao` | SID (`HX...`) do Content Template de confirmação |
| `Twilio__WebhookUrl` | URL pública do webhook, ex.: `https://SUA-API/api/whatsapp/webhook` |

Sem `AccountSid`, `AuthToken`, `ContentSidConfirmacao` e (`From` ou `MessagingServiceSid`), o envio não acontece:
o worker registra a falha no histórico e tenta de novo no ciclo seguinte (a reserva não é marcada como enviada).

## Template (Content Template Builder, categoria Utility, pt_BR)

Corpo com 6 variáveis:

1. nome do cliente
2. nome do estacionamento
3. data de entrada
4. placa
5. tipo de vaga
6. quantidade de dias

Botão **Visitar site** com URL dinâmica: `https://SEU-FRONT/confirmar?token={{7}}`.
No Twilio a numeração é única para corpo e botão, então o token da reserva é a variável `7`.
Depois de criar o template, envie para aprovação do WhatsApp e copie o SID `HX...` para `Twilio__ContentSidConfirmacao`.

## Webhook de status

O envio já manda `StatusCallback` quando `Twilio__WebhookUrl` está definido. O endpoint
`POST /api/whatsapp/webhook` valida o cabeçalho `X-Twilio-Signature` (HMAC-SHA1 com o Auth Token sobre a URL
configurada mais os parâmetros em ordem alfabética) e registra nos logs sent/delivered/read/failed/undelivered.
A URL em `Twilio__WebhookUrl` precisa ser exatamente a que o Twilio chama (mesmo esquema e domínio).

## Banco

A migration `20261228120000_RemoveEvolutionConfiguracao` remove de `Configuracoes` as colunas
`EvolutionApiUrl`, `EvolutionApiKey` e `EvolutionInstanceName`. Aplique-a antes de publicar o back novo.
Registros antigos do histórico com a ação `ConfiguracaoTesteEvolution` continuam legíveis.
