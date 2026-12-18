# Infraestrutura do Ritmado no Railway

## Acesso ao PostgreSQL

No serviço PostgreSQL, revise **Settings → Networking**. A API e o PostgreSQL devem estar no mesmo projeto e ambiente para usar o host privado do banco. Confirme o host na configuração do backend e verifique se existe um TCP Proxy público. Antes de remover um proxy ativo, confirme que a API, as migrations e a administração do banco usam um caminho autorizado que continuará funcionando. [PostgreSQL no Railway](https://docs.railway.com/databases/postgresql) · [TCP Proxy](https://docs.railway.com/networking/tcp-proxy)

Use `ConnectionStrings__DefaultConnection` com a conta de execução. A conta de migração deve possuir os objetos que o EF precisa alterar. Em um banco existente, confirme a propriedade dos objetos antes de trocar essa credencial. Garanta que a conta de execução não seja dona do banco ou das tabelas, não herde a conta de migração e não tenha `SUPERUSER`, `CREATEDB`, `CREATEROLE` ou `BYPASSRLS`. [GRANT no PostgreSQL](https://www.postgresql.org/docs/current/sql-grant.html)

Em um banco dedicado à aplicação, um administrador pode usar os comandos abaixo depois de criar as contas pelo canal de administração autorizado. Substitua `ritmado_app`, `ritmado_migrator` e `ritmado` pelos nomes reais. Execute na base da aplicação com a conta de migração proprietária dos objetos ou como administrador. O SQL inclui todas as tabelas em `public` e pressupõe que esse esquema é dedicado ao Ritmado.

```sql
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT CONNECT ON DATABASE ritmado TO ritmado_app;
GRANT USAGE ON SCHEMA public TO ritmado_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO ritmado_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO ritmado_app;
ALTER DEFAULT PRIVILEGES FOR ROLE ritmado_migrator IN SCHEMA public
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO ritmado_app;
ALTER DEFAULT PRIVILEGES FOR ROLE ritmado_migrator IN SCHEMA public
    GRANT USAGE, SELECT ON SEQUENCES TO ritmado_app;
REVOKE ALL ON TABLE public."__EFMigrationsHistory" FROM ritmado_app;
```

Valide a conexão da aplicação com `/healthz` e com um registro de teste. Verifique se `has_schema_privilege(current_user, 'public', 'CREATE')` retorna falso e se a conta tem acesso às tabelas necessárias. Confirme também que o histórico de migrations existe e permanece reservado à conta de migração.

O pre-deploy atual usa `ConnectionStrings__Migrations` se preenchida e, na ausência dela, usa a conexão padrão. No Railway, o pre-deploy recebe as variáveis do mesmo serviço. Para isolar a credencial de migração da API, use um executor de migrações autorizado com acesso à rede privada e à credencial, e desabilite o pre-deploy automático da API somente quando esse executor estiver validado. Aplique as migrations nesse executor antes de cada deploy e mantenha no serviço web apenas a credencial de execução. [Pre-deploy no Railway](https://docs.railway.com/deployments/pre-deploy-command)

## Certificados, proxy e cookies

`SSL Mode=Require` exige criptografia. Para verificar também a cadeia do certificado e o nome do servidor, use `SSL Mode=VerifyFull`. O `Host` da conexão deve ser o nome coberto pelo certificado. Instale a CA confiável no contêiner ou informe `Root Certificate=/caminho/ca.crt`. Se a migração roda no pre-deploy, esse arquivo também precisa existir no contêiner de migração, que roda sem volumes montados. Valide ambas as conexões em um ambiente de teste antes de alterar a produção. Com a mesma configuração da aplicação, confirme que a conexão funciona e que um nome divergente ou uma CA diferente é rejeitado. `pg_stat_ssl.ssl=true` confirma criptografia, enquanto o teste do nome confirma a validação pelo cliente. [TLS no Npgsql](https://www.npgsql.org/doc/security.html) · [Pre-deploy no Railway](https://docs.railway.com/deployments/pre-deploy-command)

Use `Hosting__PublicOrigin` e `AllowedHosts` com o domínio real da aplicação e mantenha a origem de CORS restrita ao frontend. Configure `Hosting__TrustedProxy` somente quando o IP do proxy imediato for conhecido. Se houver volume de chaves, monte-o em `/var/lib/fitnessanalytics` e valide o login antes e depois de um reinício. O script de início cria o diretório de chaves com permissões restritas. Restrinja o acesso ao volume, pois as chaves permitem ler cookies e links protegidos.

## Logs

Em produção, o backend registra o tipo de erro, o SQLSTATE quando disponível e o identificador da requisição. Os logs de comandos do EF e Npgsql e os detalhes de erros do PostgreSQL ficam desabilitados na aplicação. Confira também o painel **Observability** e a configuração do próprio PostgreSQL, que têm logs separados. Revise quem pode consultar ou exportar logs, mantenha apenas o prazo necessário segundo a política do projeto e confirme a retenção disponível no plano. Monitore erros `5xx` e `/healthz` usando contas de teste. Ao conferir amostras, verifique a ausência de cookies, tokens, e-mails, senhas e valores das avaliações. [Operação e logs no Railway](https://docs.railway.com/platform/advanced-concepts)

## Ensaio de recuperação

O backup automático do Railway está adiado por custo. Use dados sintéticos para ensaiar o procedimento. Crie um banco de destino vazio e isolado, com nome diferente do banco de origem. Use clientes PostgreSQL compatíveis com a versão do servidor e configure as credenciais por um mecanismo local protegido. Exemplo com os serviços de conexão `ritmado_origem_teste` e `ritmado_restauro_teste` do libpq.

```text
pg_dump --format=custom --file=ritmado-teste.dump --dbname=service=ritmado_origem_teste
pg_restore --list ritmado-teste.dump
pg_restore --exit-on-error --single-transaction --no-owner --no-privileges --dbname=service=ritmado_restauro_teste ritmado-teste.dump
```

Reaplique os privilégios no destino e compare o histórico de migrations e os registros esperados. Para um ensaio com a aplicação, configure outro backend com o banco restaurado e credenciais de teste. Valide login, acesso a registros e isolamento entre contas. Registre data, duração e resultado sem copiar dados pessoais para o relatório. Para cópias reais autorizadas, guarde os arquivos criptografados fora do repositório e reaplique exclusões antes de liberar uma versão restaurada. [pg_dump](https://www.postgresql.org/docs/current/app-pgdump.html) · [pg_restore](https://www.postgresql.org/docs/current/app-pgrestore.html)
