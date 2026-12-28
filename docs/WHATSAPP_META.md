# Envio de confirmações via WhatsApp Cloud API (Meta)

O envio ativo (confirmação antes da entrada, feito pelo `ConfirmacaoReservaWorker`) usa **só a Cloud API oficial da Meta**.
A Evolution API foi removida. Os links `wa.me` (cliente -> estacionamento) não usam API e não mudam.

## Variáveis de ambiente (Railway)

| Variável | Valor |
|---|---|
| `WhatsApp__Meta__PhoneNumberId` | ID do número no WhatsApp Manager (não é o telefone) |
| `WhatsApp__Meta__AccessToken` | token **permanente** de usuário do sistema |
| `WhatsApp__Meta__TemplateConfirmacao` | nome do template aprovado (padrão `confirmacao_reserva`) |
| `WhatsApp__Meta__IdiomaTemplate` | padrão `pt_BR` |
| `WhatsApp__Meta__ApiVersion` | padrão `v21.0` |
| `WhatsApp__Meta__WebhookVerifyToken` | texto livre, o mesmo digitado no painel da Meta |
| `WhatsApp__Meta__AppSecret` | App Secret do app (valida a assinatura do webhook) |

Sem `PhoneNumberId` e `AccessToken` o envio não acontece: o worker registra a falha no histórico e tenta de novo
no ciclo seguinte (a reserva não é marcada como enviada).

## Conta Meta

A conta comercial (Meta Business) e a conta do WhatsApp Business (WABA) devem ficar no nome da cliente, com o
número dela registrado na Cloud API. Um número registrado na API deixa de funcionar no aplicativo comum do WhatsApp.
Crie um app no Meta for Developers com o produto WhatsApp, gere o token permanente de um usuário do sistema
(permissão `whatsapp_business_messaging`) e anote o Phone Number ID.

## Template (categoria Utility, pt_BR) — nome sugerido: `confirmacao_reserva`

Corpo (6 variáveis, nesta ordem):

```
Olá {{1}}! Sua reserva no {{2}} foi registrada.

Entrada: {{3}}
Placa: {{4}}
Vaga: {{5}}
Dias: {{6}}

Para confirmar, toque no botão abaixo. Se a reserva não for confirmada antes da data de entrada, ela será cancelada automaticamente.
```

Botão: tipo **Visitar site**, texto `Confirmar reserva`, URL dinâmica `https://SEU-FRONT/confirmar?token={{1}}`.
O sistema envia só o token da reserva como parâmetro do botão. A parte fixa da URL deve ser a mesma de `UrlConfirmacaoFrontend`.
(Na Meta a numeração do botão recomeça em `{{1}}`, separada da do corpo.)

## Webhook

URL: `https://SEU-BACK/api/whatsapp/webhook` (GET para verificação, POST para eventos).
Assinar o campo `messages` do app. O POST só é aceito com assinatura `X-Hub-Signature-256` válida.
Hoje os status de entrega (`sent`, `delivered`, `read`, `failed`) só vão para o log; entregas `failed` aparecem como warning.

## Banco

A migration `20261228120000_RemoveEvolutionConfiguracao` remove de `Configuracoes` as colunas
`EvolutionApiUrl`, `EvolutionApiKey` e `EvolutionInstanceName`. Registros antigos do histórico com a ação
`ConfiguracaoTesteEvolution` continuam legíveis.

## Ligar em produção

1. Testar com o número de teste da Meta (até 5 destinatários) e o template aprovado.
2. Piloto com poucas reservas, conferindo `delivered` nos logs.
3. Só então confiar no cancelamento automático: se o envio falha, a reserva NÃO é marcada como enviada e o worker tenta de novo.
