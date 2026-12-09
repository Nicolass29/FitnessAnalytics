# Fitness Analytics

Aplicação web para acompanhar peso, medidas corporais, alimentação e treinos. O frontend em React consulta a API ASP.NET Core, que grava os dados no PostgreSQL.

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

A página inicial e a ficha de exemplo são públicas. O importador e as telas pessoais exigem login. O ASP.NET Core usa Auth0 Universal Login, OpenID Connect com PKCE e uma sessão HTTPS com cookie `HttpOnly`. O React recebe um token antifalsificação para enviar formulários e alterações à API. [OpenID Connect no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-oidc-web-authentication?view=aspnetcore-10.0)

### Configurar o Auth0

Crie uma **Regular Web Application** no seu tenant e habilite a conexão de usuários desejada. Use o método de autenticação **POST** no endpoint de token. Configure a verificação de e-mail para novos cadastros e habilite a política de MFA desejada no tenant. O primeiro acesso exige e-mail verificado. [Aplicações web no Auth0](https://developer.auth0.com/resources/get-started/web-app/aspnet-core)

| Configuração no Auth0 | Desenvolvimento |
| --- | --- |
| Allowed Callback URLs | `https://localhost:61869/api/auth/callback` |
| Allowed Logout URLs | `https://localhost:61869/` |

Em produção, cadastre as URLs HTTPS equivalentes com o domínio público. Sirva o frontend e `/api` na mesma origem, encaminhando também `/api/auth/callback` à API. O logout encerra a sessão local e redireciona ao Auth0. [Logout no Auth0](https://auth0.com/docs/authenticate/login/logout/redirect-users-after-logout)

### Executar localmente

Você precisa do SDK .NET 10, Node.js 22.12+ ou 24 e PostgreSQL. Na raiz do projeto, configure os valores abaixo com **user-secrets** em desenvolvimento. Substitua os exemplos pelos dados locais. Em produção, use o gerenciador de segredos da hospedagem ou as variáveis `Auth0__Authority`, `Auth0__ClientId`, `Auth0__ClientSecret`, `Auth0__PublicOrigin` e `ConnectionStrings__DefaultConnection`. Persista as chaves do ASP.NET Core Data Protection e compartilhe-as entre réplicas da API.

```powershell
dotnet dev-certs https --trust
dotnet user-secrets set "Auth0:Authority" "https://SEU-TENANT.auth0.com" --project FitnessAnalytics.Server
dotnet user-secrets set "Auth0:ClientId" "SEU_CLIENT_ID" --project FitnessAnalytics.Server
dotnet user-secrets set "Auth0:ClientSecret" "SEU_CLIENT_SECRET" --project FitnessAnalytics.Server
dotnet user-secrets set "Auth0:PublicOrigin" "https://localhost:61869" --project FitnessAnalytics.Server
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=fitnessanalytics_dev;Username=SEU_USUARIO;Password=SUA_SENHA" --project FitnessAnalytics.Server
```

**Banco existente.** Aplique a migração aditiva com um usuário que tenha permissão de criar a tabela. Ajuste host, usuário e banco ao seu ambiente. Se a senha de conexão que esteve no histórico do Git ainda estiver ativa, faça a rotação no Postgres e atualize o segredo da API.

```powershell
psql -h localhost -U SEU_USUARIO -d fitnessanalytics_dev -W -v ON_ERROR_STOP=1 -f FitnessAnalytics.Server/Data/Sql/001_user_identities.sql
```

**Banco vazio de desenvolvimento.** Crie o banco e execute `dotnet run --project FitnessAnalytics.Server --launch-profile http -- --init-dev-db`. O comando cria o esquema completo. Em um banco já inicializado, use a migração acima.

**Perfis antigos.** O vínculo é identificado pelo par único `issuer` e `subject`. Contas novas são criadas no primeiro login. Se o e-mail já estiver cadastrado, o administrador deve comprovar a titularidade do perfil, obter o emissor exato (incluindo a barra final do Auth0) e o identificador do usuário no tenant, e inserir o vínculo com o `users.id` correto em `public.user_identities`. O histórico permanece associado ao mesmo perfil.

Inicie a API em HTTPS na raiz do projeto.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project FitnessAnalytics.Server --no-launch-profile --urls https://localhost:7112
```

Em outro terminal, inicie o frontend e abra o [Fitness Analytics](https://localhost:61869). A ficha de exemplo também funciona com o frontend isolado.

```powershell
cd fitnessanalytics.client
npm ci
$env:VITE_DEV_HTTPS = "true"
npm run dev
```

## Verificar o projeto

O teste de integração usa um provedor OIDC simulado e um banco em memória. Para repetir o teste no PostgreSQL, defina `FITNESS_TEST_POSTGRES` com a conexão de um banco de testes com o esquema preparado. Cada execução grava duas contas e uma avaliação nesse banco.

```powershell
dotnet test FitnessAnalytics.Server.Tests
cd fitnessanalytics.client
npm run lint
npm run build
```
