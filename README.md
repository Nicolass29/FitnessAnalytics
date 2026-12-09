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

## Executar localmente

Você precisa do SDK .NET 10, do Node.js 22.12+ ou 24 e de um servidor PostgreSQL.

1. Crie um banco PostgreSQL vazio para desenvolvimento, como `fitnessanalytics_dev`. O usuário da conexão precisa de permissão para criar tabelas nesse banco.
2. Na raiz do projeto, configure a conexão, inicialize o banco e inicie a API. Os exemplos abaixo usam PowerShell.

   ```powershell
   $env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=fitnessanalytics_dev;Username=postgres;Password=SUA_SENHA"

   dotnet run --project FitnessAnalytics.Server --launch-profile http -- --init-dev-db
   dotnet run --project FitnessAnalytics.Server --launch-profile http
   ```

   O comando `--init-dev-db` cria o esquema em um banco vazio e cadastra o usuário de desenvolvimento definido em `FitnessAnalytics.Server/appsettings.Development.json`. Ele pode ser repetido no mesmo banco sem duplicar o usuário. Para usar um banco existente, o esquema deve corresponder ao modelo atual.

3. Abra outro terminal na raiz do projeto e inicie o frontend.

   ```powershell
   cd fitnessanalytics.client
   npm ci
   $env:VITE_DEV_HTTPS = "false"
   npm run dev
   ```

4. Abra o [Fitness Analytics](http://localhost:61869). A [documentação interativa da API](http://localhost:5032/swagger) mostra as rotas e os formatos das requisições.

O Vite encaminha as requisições de `/api` para a API. Se a porta do backend mudar, defina `VITE_API_PROXY_TARGET` no terminal do frontend antes de iniciar o Vite. O perfil `https` usa a API na porta `7112` e requer o certificado de desenvolvimento do .NET.

Nesta versão, o ambiente Development usa uma conta local definida em `DevUser:Email`. Mantenha a API de desenvolvimento acessível somente em ambiente local.

## Autenticação para uso com várias contas

A prévia em `/` funciona no navegador, sem acessar a API. O importador e o treino pessoal usam a conta de desenvolvimento. O projeto ainda precisa de autenticação individual para receber usuários reais.

Para esta aplicação React e ASP.NET Core, a proposta é usar **Auth0 Universal Login** com OpenID Connect. O Auth0 cuida do cadastro, login, recuperação da conta e segundo fator. O PostgreSQL existente continua armazenando fichas, sessões e avaliações. [Auth0 para ASP.NET Core](https://developer.auth0.com/resources/get-started/web-app/aspnet-core)

1. Registrar o backend como aplicação web no Auth0 e configurar os endereços HTTPS de callback e logout. Usar o fluxo de código com PKCE no ASP.NET Core e manter o segredo do cliente no servidor. Entregar ao navegador uma sessão por cookie `HttpOnly` e `Secure`. [OpenID Connect no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-oidc-web-authentication?view=aspnetcore-10.0)
2. Criar uma migração aditiva com uma tabela de identidades que ligue o par único `(issuer, subject)` ao `users.id`. Substituir `DevCurrentUserService` por uma implementação de `ICurrentUserService` que consulte esse vínculo após validar a identidade. Para vincular históricos antigos, exigir comprovação de titularidade antes de associar a conta.
3. Exigir autorização nos controllers de dados, aplicar proteção antifalsificação às operações de escrita e servir React e API na mesma origem. Ao entrar pelo importador, devolver o usuário à importação após o login. Validar com duas contas que cada pessoa só consegue consultar e alterar os próprios registros.
4. Fornecer `ConnectionStrings__DefaultConnection` e o segredo OIDC pelo ambiente ou por um gerenciador de segredos. A configuração versionada contém uma senha de conexão local. Se ela estiver em uso, substituí-la no PostgreSQL e removê-la da configuração versionada.

## Verificar o projeto

```powershell
dotnet build FitnessAnalytics.Server
cd fitnessanalytics.client
npm run lint
npm run build
```
