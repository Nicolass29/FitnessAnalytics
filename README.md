# Fitness Analytics

Aplicação web para acompanhar peso, medidas corporais, alimentação e treinos. Cada conta tem seu próprio histórico. O frontend em React consulta a API ASP.NET Core, que usa Identity para autenticação e PostgreSQL para persistência.

![Dashboard com indicadores e gráfico de evolução do peso](docs/imagens/dashboard.png)

## O que você pode acompanhar

| Tela | Recursos |
| --- | --- |
| Início | Ficha de exemplo interativa para registrar uma série e consultar a carga na sessão seguinte |
| Dashboard | Peso recente, metas de calorias e proteína e dias com treino nos últimos 30 dias |
| Peso e medidas | Cadastro e importação de avaliações, histórico, gráficos e análise corporal |
| Alimentação | Dieta atual, registro de refeições, adesão e importação de planilhas |
| Treinos | Planos de treino, séries de musculação e cardio, adesão e importação de planilhas |
| Meu perfil | Nome, data de nascimento, sexo e altura usados nas análises |

## Telas da aplicação

Capturas do ambiente de desenvolvimento com dados fictícios.

| Peso e medidas | Alimentação | Treinos |
| --- | --- | --- |
| [![Resumo de medidas e análise corporal](docs/imagens/peso-e-medidas.png)](docs/imagens/peso-e-medidas.png) | [![Dieta atual e registro de refeições](docs/imagens/alimentacao.png)](docs/imagens/alimentacao.png) | [![Plano de treino com exercícios e registro de séries](docs/imagens/treinos.png)](docs/imagens/treinos.png) |

## Autenticação e banco de dados

A página inicial e a ficha de exemplo são públicas. As telas pessoais e o importador exigem uma sessão. Use `/register` para criar uma conta e `/login` para entrar com e-mail e senha. A senha deve ter de 12 a 128 caracteres, com maiúscula, minúscula, número e símbolo. O ASP.NET Core Identity armazena o hash da senha e bloqueia o login por 15 minutos depois de cinco tentativas malsucedidas. O identificador do perfil continua associado ao histórico de avaliações, refeições e treinos.

A API usa um cookie de sessão HTTPS, `HttpOnly` e `SameSite=Lax`, com validade de oito horas. O frontend consulta `GET /api/auth/me` ao abrir a aplicação. Para chamar a API diretamente, obtenha um token de `GET /api/auth/csrf` e envie-o no cabeçalho `X-CSRF-Token` junto com o cookie nas operações de alteração, incluindo cadastro, login e logout. Após o login, use o token retornado por `GET /api/auth/me`, que pertence à sessão autenticada.

| Endpoint | Resultado |
| --- | --- |
| `GET /api/auth/csrf` | Retorna o token antifalsificação para a sessão atual |
| `POST /api/auth/register` | Cria uma conta com `name`, `email` e `password`. Retorna `201` ou `409` se o e-mail já estiver em uso |
| `POST /api/auth/login` | Autentica com `email` e `password`, define o cookie e retorna `204` |
| `GET /api/auth/me` | Retorna `id`, `email`, `nome`, `avatarUrl`, `authenticated`, `googleLinked`, `roles` e `csrfToken`. Para visitantes, retorna `401` |
| `POST /api/auth/logout` | Encerra a sessão. Retorna `204` no login local ou a URL de saída para sessões Auth0 |

As rotas privadas retornam `401` em JSON quando a sessão está ausente ou expirada e `403` quando falta permissão. O frontend redireciona para o login ao receber `401` de uma rota privada.

### Configurar e migrar o PostgreSQL

Instale o SDK .NET 10, Node.js 22.12+ ou 24 e PostgreSQL. Configure a conexão local com user-secrets.

```powershell
dotnet dev-certs https --trust
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=fitnessanalytics_dev;Username=SEU_USUARIO;Password=SUA_SENHA" --project FitnessAnalytics.Server
dotnet tool install --global dotnet-ef --version 10.0.12
```

Para um banco vazio, execute as migrations abaixo. Em Development, o comando `dotnet run --project FitnessAnalytics.Server --launch-profile http -- --init-dev-db` também aplica as migrations.

Para um banco criado antes das migrations do EF, confirme que o esquema anterior da aplicação está em `public`. Se a tabela `user_identities` estiver ausente, aplique primeiro o [script de vínculos do Auth0](FitnessAnalytics.Server/Data/Sql/001_user_identities.sql). Em seguida, registre o esquema existente como ponto de partida. Esse passo mantém os dados e permite aplicar somente as migrations pendentes.

```powershell
psql -h localhost -U SEU_USUARIO -d fitnessanalytics_dev -W -v ON_ERROR_STOP=1 -f FitnessAnalytics.Server/Data/Sql/002_baseline_existing.sql
```

Aplique as migrations no banco configurado.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project FitnessAnalytics.Server
```

### Executar localmente

No VS Code, abra a pasta `FitnessAnalytics` com **Arquivo → Abrir Pasta**. Use **Terminal → Novo Terminal** para abrir dois terminais PowerShell. Na primeira configuração do banco, siga a seção anterior para aplicar as migrations.

No primeiro terminal, a partir da raiz do projeto, inicie a API em HTTPS.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project FitnessAnalytics.Server --no-launch-profile --urls https://localhost:7112
```

No segundo terminal, também a partir da raiz, inicie o frontend. Execute `npm.cmd ci` na primeira vez ou após mudanças nas dependências.

```powershell
cd fitnessanalytics.client
npm.cmd ci
npm.cmd run dev
```

Mantenha os dois terminais abertos e acesse o [Fitness Analytics](https://localhost:61869). Se o frontend já estiver rodando, reutilize-o. Use `Ctrl+C` no terminal da API para encerrá-la antes de iniciá-la por outra sessão de depuração. Isso libera o executável de Debug para a próxima compilação.

O Vite encaminha `/api` para a API durante o desenvolvimento. Se servir o frontend e a API em origens HTTPS distintas do mesmo site, informe a origem exata do frontend em `Frontend__Origin` no servidor e a origem da API em `VITE_API_BASE_URL` durante o build do frontend. Em produção, configure `ConnectionStrings__DefaultConnection` no gerenciador de segredos da hospedagem e persista as chaves do ASP.NET Core Data Protection entre reinicializações e réplicas.

Se a senha de conexão que esteve no histórico do Git ainda estiver ativa, troque-a no PostgreSQL e atualize o segredo da API.

### Login com Google

1. No Google Auth Platform, configure **Branding** e **Audience** para o Fitness Analytics. Escolha **External** se usuários de fora da sua organização Google Workspace puderem entrar. [Documentação do Console](https://support.google.com/cloud/answer/15544987)
2. Em **Clients**, crie um cliente OAuth do tipo **Web application**. Em **Authorized redirect URIs**, cadastre exatamente `https://localhost:61869/api/auth/google/oauth-response` para o fluxo local com o proxy do Vite. Em produção, use o domínio HTTPS que recebe as requisições da API e o mesmo caminho. [Configuração de clientes OAuth](https://support.google.com/cloud/answer/15549257)
3. Guarde o **Client ID** e o **Client secret** no backend. O fluxo usa os escopos `openid`, `profile` e `email`.

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "SEU_CLIENT_ID" --project FitnessAnalytics.Server
dotnet user-secrets set "Authentication:Google:ClientSecret" "SEU_CLIENT_SECRET" --project FitnessAnalytics.Server
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project FitnessAnalytics.Server
```

Em produção, use `Authentication__Google__ClientId` e `Authentication__Google__ClientSecret`. Atrás de um proxy, preserve o host público e configure o encaminhamento HTTPS de forma que o ASP.NET Core reconheça a origem pública da API. Se usar `VITE_API_BASE_URL` para acessar uma API em outra origem do mesmo site, cadastre a URI do domínio da **API** no Google e configure `Frontend__Origin` para a origem do React.

Depois de reiniciar o backend, abra `https://localhost:61869` e clique em **Entrar com Google**. O Google envia o código a `/api/auth/google/oauth-response`. O middleware troca o código no servidor e encaminha o navegador a `/api/auth/google/callback`, que conclui o login pelo Identity.

O primeiro login com e-mail disponível cria um perfil. Se o e-mail já estiver em uso, entre com a conta Fitness Analytics existente e escolha **Meu perfil → Vincular Google**. O vínculo preserva o histórico e usa o identificador estável da conta Google.

### Acesso opcional pelo Auth0

Perfis vinculados ao Auth0 continuam acessíveis por **Entrar com Auth0** enquanto o provedor estiver configurado. O vínculo usa o emissor e o identificador do usuário no provedor. O cadastro local só cria perfis com e-mails disponíveis. Se um usuário com perfil anterior precisar de um novo vínculo, o administrador deve confirmar a titularidade e registrar o par de emissor e identificador em `public.user_identities`.

Configure o Auth0 como **Regular Web Application** com autenticação **POST** no endpoint de token e verificação de e-mail. Sirva o frontend e `/api` na mesma origem pública do fluxo Auth0. Em desenvolvimento, use `https://localhost:61869/api/auth/callback` como callback e `https://localhost:61869/` como destino de logout. Em produção, use as URLs equivalentes da sua origem pública.

```powershell
dotnet user-secrets set "Auth0:Authority" "https://SEU-TENANT.auth0.com" --project FitnessAnalytics.Server
dotnet user-secrets set "Auth0:ClientId" "SEU_CLIENT_ID" --project FitnessAnalytics.Server
dotnet user-secrets set "Auth0:ClientSecret" "SEU_CLIENT_SECRET" --project FitnessAnalytics.Server
dotnet user-secrets set "Auth0:PublicOrigin" "https://localhost:61869" --project FitnessAnalytics.Server
```

## Verificar o projeto

Os testes de integração cobrem cadastro, login local e federado, vínculo com o Google, logout, bloqueio por tentativas, CORS, CSRF e isolamento de dados. Por padrão, usam um banco em memória e provedores simulados. Para rodar os testes no PostgreSQL, aplique as migrations em um banco de testes dedicado e defina `FITNESS_TEST_POSTGRES` com a conexão desse banco. Os testes gravam contas, uma role e avaliações.

```powershell
dotnet test FitnessAnalytics.Server.Tests
cd fitnessanalytics.client
npm run lint
npm run build
```
