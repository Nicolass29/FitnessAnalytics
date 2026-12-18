# Atendimento aos titulares e restauração de backups

## Operação do canal no piloto

1. Use uma caixa dedicada no domínio do Ritmado, com autenticação multifator, acesso restrito e uma pessoa de referência para ausências, se houver. Publique o endereço no aviso e na área de configurações depois de receber e responder a uma mensagem de teste enviada de fora da organização.
2. Classifique a solicitação, registre o protocolo e calcule o prazo aplicável. Peça inicialmente o e-mail da conta e uma descrição do pedido. Confirme a identidade por um meio proporcional, como confirmação iniciada na conta autenticada. Trate a recuperação de acesso pelo fluxo de autenticação. Evite solicitar senha, métricas corporais ou documentos no primeiro contato.
3. Para acesso e correção, indique **Meu perfil** quando o campo puder ser editado. Para outros dados, encaminhe internamente a solicitação verificada. Oriente a baixar a cópia em **Configurações → Meus dados**. Se a equipe entregar uma cópia, use um meio privado acessível apenas ao titular verificado.
4. Para exclusão, oriente o titular a entrar novamente e confirmar em **Configurações → Meus dados**. Em piloto por convite, retire o e-mail da lista de acesso e aplique a configuração para impedir recriação pelo mesmo convite. Registre as exclusões efetivadas pelo canal e pelo autoatendimento no controle operacional descrito abaixo.

## Exclusões após restaurar uma cópia

1. Antes de aceitar dados reais, configure um registro protegido separado do banco restaurado e capture todas as exclusões confirmadas, inclusive as feitas no app. A v2 ainda precisa de um mecanismo operacional para essa captura. O registro usa o identificador da instância, ID interno da conta, data de criação da conta e data da exclusão confirmada. Guarde pelo menos até vencer a última cópia anterior à exclusão. Uma restauração depende da disponibilidade e integridade desse registro.
2. Restaure a cópia em ambiente isolado, mantenha a API fechada ao público e aplique as migrations da versão que pretende liberar. Compare a data da cópia com o registro e selecione as exclusões posteriores. Antes de excluir, confira o identificador da instância, o ID e a data de criação para evitar atingir uma conta diferente se um ID tiver sido reutilizado. Se a conta já estiver ausente, registre o resultado. Se a identificação divergir, investigue antes de liberar o ambiente.
3. Para cada conta confirmada, o operador autorizado executa o [SQL de reaplicação](../FitnessAnalytics.Server/Data/Sql/reaplicar-exclusao.sql) na restauração isolada. A limpeza segue a ordem da [exclusão no app](../FitnessAnalytics.Server/Service/AccountDataService.cs). Quando a rotina do app mudar, revise o SQL antes de usar. Configure a conexão ao banco isolado com as credenciais de operação e use o ID e a data UTC do registro validado.

   ```powershell
   psql -X -v "conta_id=$contaId" -v "conta_criada_em=$contaCriadaEmUtc" -f FitnessAnalytics.Server/Data/Sql/reaplicar-exclusao.sql
   ```

4. Verifique a ausência da conta e seus dados dependentes, a remoção dos vínculos profissionais e a preservação das outras contas. Confira também a lista de convidados e invalide sessões anteriores à restauração antes de reabrir. Registre quem executou, o resultado e as divergências. O ambiente só volta a receber tráfego após conciliar todas as exclusões aplicáveis.

## Ensaio com contas fictícias

| Cenário | Resultado esperado |
| --- | --- |
| Duas contas consultam os próprios perfis e uma corrige o nome ou e-mail de contato | O dado corrigido aparece para a própria conta. O perfil e os dados da segunda permanecem intactos. |
| Cada conta baixa seu ZIP | Cada ZIP contém apenas os dados e os vínculos pertinentes ao titular. Hashes, tokens e códigos de convite ficam fora da exportação. |
| Titular, profissional e terceira conta testam convite, aceite e revogação | Só o destinatário pode aceitar. O acesso fica restrito ao escopo escolhido e termina com a revogação. |
| Titular tenta excluir sem a confirmação e depois confirma com login recente | A primeira solicitação é recusada. A segunda encerra a sessão e remove a conta e seus vínculos, preservando a segunda conta. |
| Operador restaura uma cópia tomada antes da exclusão | A conta reaparece apenas na cópia isolada. Depois da reaplicação, a conta e os vínculos desaparecem, e a segunda conta continua funcionando. Repetir a verificação não produz nova exclusão. |
