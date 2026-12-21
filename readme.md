# API de Escala ⛪

API em **ASP.NET Core (.NET 10)** para gerenciamento de escalas de ministérios:
cadastro de membros e ministérios, geração de escalas e confirmação de presença.
Projeto **público, voluntário e sem finalidade financeira**. Persistência em
**SQLite** (EF Core), autenticação JWT e Docker.

> Integração com WhatsApp e painel web são ideias futuras, ainda não implementadas.

## Papéis

- **admin** — cadastra membros/ministérios/usuários, gera e edita escalas.
- **member** (membro escalável) — faz login, vê as próprias escalas e confirma presença.

Papéis legados são normalizados: `boss` → `admin`, `user` → `member`.
O cadastro de usuário é feito só pelo admin (convite); não há cadastro público.

## Como rodar

Requer o SDK do **.NET 10**.

```bash
export Jwt__Secret="um-segredo-longo-com-pelo-menos-32-bytes"
export Admin__UserName="admin"
export Admin__Password="troque-esta-senha"
dotnet run
```

Na primeira subida, as migrations criam o banco SQLite
(`schedule-ministry.db`, configurável em `ConnectionStrings__DefaultConnection`)
e, se não houver nenhum usuário, o primeiro admin é criado a partir de
`Admin__UserName`/`Admin__Password` (e `Admin__Name`, opcional).
Depois do primeiro login, troque a senha e remova essas variáveis.

Com Docker:

```bash
cp .env.example .env   # preencha Jwt__Secret e Admin__*
docker compose up --build
```

O banco fica no volume `escala-data` (`/data/schedule-ministry.db`).

## Configuração

| Variável | Descrição |
|---|---|
| `Jwt__Secret` | Segredo de assinatura do JWT (obrigatório, mínimo 32 bytes). Nunca versione. |
| `Jwt__Issuer` / `Jwt__Audience` | Emissor/audiência do token (padrão `schedule-ministry`). |
| `Jwt__ExpirationHours` | Validade do token em horas (padrão 12). |
| `ConnectionStrings__DefaultConnection` | Ex.: `Data Source=/data/schedule-ministry.db`. |
| `Admin__UserName`, `Admin__Password`, `Admin__Name` | Primeiro admin (só quando não há usuários). |
| `Cors__Origins__0` | Origem liberada no CORS (repita com `__1`, `__2`...). Sem origem configurada, nenhum CORS é liberado. |

Veja `.env.example`. O documento OpenAPI fica em `/openapi/v1.json` e a saúde
da API em `/health`.

## Endpoints principais

| Método e rota | Quem | Descrição |
|---|---|---|
| `POST /api/user/login` | público | Login, retorna o token JWT. |
| `POST /api/user` | admin | Cria usuário (`role`: `admin` ou `member`, `memberId` opcional). |
| `GET /api/user/me` | logado | Dados do usuário do token. |
| `PUT /api/user` | logado/admin | Edita o próprio usuário (admin edita qualquer um). |
| `DELETE /api/user/{id}/inactive` | próprio/admin | Inativa usuário (não loga mais nem usa token). |
| `GET /member`, `GET /member/{id}` | logado | Lista paginada (`page`, `pageSize`) e detalhe. |
| `POST/PUT/DELETE /member` | admin | Cadastra, edita, inativa (`DELETE /member/delete/{id}` exclui). |
| `GET /ministry`, `GET /ministry/{id}` | logado | Lista paginada e detalhe. |
| `POST/PUT/DELETE /ministry` | admin | Cadastra, edita, inativa/exclui. |
| `GET /schedule?date=` ou `?from=&to=` | logado | Escalas do dia ou do período. |
| `GET /schedule/mine` | membro | Próprias escalas. |
| `POST /schedule` | admin | Cria escala (data, evento, ministério). |
| `POST /schedule/member` | admin | Escala membros com função (valida duplicidade e conflito de horário). |
| `PUT /schedule/member/confirm?scheduleId=` | membro | Confirma presença na própria escala. |
| `PUT/DELETE /schedule`, `/schedule/member` | admin | Edita/inativa escala e membros escalados. |

Erros seguem o padrão `{ "error": "mensagem" }` com 400/401/403/404/409
conforme o caso; erro interno retorna 500 sem vazar detalhe.

## Backup do SQLite

Pare a API (ou use o comando `.backup` do `sqlite3`) e copie o arquivo `.db`:

```bash
sqlite3 schedule-ministry.db ".backup backup.db"
```

No Docker, o arquivo vive no volume `escala-data`.

## Testes

```bash
dotnet test -c Release
```

Testes de integração sobem a API com SQLite temporário e cobrem login
admin/membro, cadastro, geração de escala, confirmação de presença,
autorização (401/403), duplicidade (409), usuário inativo e regressões
conhecidas. O CI (GitHub Actions) roda build + testes a cada push/PR.

## Licença

MIT — veja [LICENSE](LICENSE).
