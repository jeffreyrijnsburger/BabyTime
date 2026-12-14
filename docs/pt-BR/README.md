# BabyTime em português

BabyTime é um painel familiar que você pode hospedar no seu próprio servidor. Duas contas compartilham mamadas, medições, tarefas, compras, fotos, arquivos e mensagens. Cada conta tem sua própria página inicial e cor de destaque.

Escolha **Português** no menu de idiomas da tela de login ou na barra superior. As capturas mostram uma família fictícia na interface em inglês.

![Painel familiar com perfil do bebê, lembretes e tarefas](../screenshots/dashboard.png)

## Mamadas

Em **Mamadas**, selecione o bebê e toque em **Iniciar à esquerda** ou **Iniciar à direita**. Você pode trocar de lado durante a mamada, pausar e selecionar um lado para retomar. **Finalizar** salva uma única mamada com os tempos de cada lado. O cronômetro continua salvo no servidor se a página for recarregada. Em navegadores compatíveis, a tela permanece ligada enquanto o cronômetro está rodando e a aba está visível.

Depois de finalizar, informe se houve regurgitação, fralda molhada ou fezes. Cada resposta é salva separadamente. Use **Registrar mais tarde** para fechar as perguntas e voltar às observações da última mamada depois. Para registrar uma mamada anterior, escolha **Adicionar registro**. Marque um lado ou os dois, selecione qual foi o último e deixe em branco os minutos que não souber. Você também pode registrar apenas uma observação ou acrescentar uma nota.

**Próxima mamada** calcula cinco horários possíveis, 3, 3½, 4, 4½ e 5 horas após o início da última mamada. Use **Dia**, **Semana** e **Mês**, o seletor de data e os filtros de lado e regurgitação para revisar o histórico. Também é possível pesquisar nas notas.

![Cronômetro, horários da próxima mamada e gráfico](../screenshots/feeding.png)

![Regurgitação, urina e fezes após a mamada](feeding-observations.png)

## Extração de leite

Em **Extração de leite**, escolha o bebê, a data e a hora. Informe os mililitros de cada lado e acrescente uma observação se quiser. Deixe em branco o lado sem registro ou informe `0` quando mediu zero. Use o intervalo de datas para consultar sessões e totais. Você pode editar, excluir e exportar o período selecionado em PDF. Você também pode informar a duração em minutos.

![Registro de extração de leite](../screenshots/pumping.png)

## Peso, comprimento e temperatura

Cada medição tem página própria, gráfico, histórico e exportação. Registre o peso em gramas, o comprimento em centímetros e a temperatura em graus Celsius. Selecione o bebê, informe data, hora e valor e salve. Use 7, 30 ou 90 dias, **Todas as datas** ou um intervalo personalizado para atualizar o gráfico e a lista. Abra uma medição salva para corrigi-la ou excluí-la. O gráfico de temperatura mostra faixas coloridas e links de referência.

![Gráfico de peso, seletor de período e formulário](../screenshots/weight.png)

[Comprimento](../screenshots/length.png) · [Temperatura](../screenshots/temperature.png)

## Organização da família

- **Perfis e painel.** Registre o nome, a data de nascimento, o início da gestação ou a data prevista do parto. O painel reúne idade ou progresso da gestação, lembretes e próximas tarefas. [Perfis](../screenshots/baby-profiles.png)
- **Lista de tarefas.** Atribua responsáveis, defina prazos e prioridades, anexe fotos ou links e filtre por status, categoria ou responsável. [Tarefas](../screenshots/checklist.png)
- **Compras.** Guarde quantidades, preços estimados e links de produtos. Marque o que já foi comprado e veja o total e o valor restante. [Compras](../screenshots/purchases.png)
- **Fotos, arquivos e conversas.** Adicione fotos com legendas, compartilhe documentos para baixar e envie mensagens ao outro responsável. [Fotos](../screenshots/photos.png) · [Arquivos](../screenshots/files.png) · [Conversas](../screenshots/chat.png)
- **PDF.** Baixe uma seção ou o dossiê completo no painel. O PDF de medições usa o bebê e o intervalo selecionados. O PDF de mamadas inclui os registros salvos de todos os perfis. Os links para arquivos originais exigem login.

## Android e configurações

O aplicativo exige Android 11 ou mais recente e uma conexão com a Internet. Para entrar pelo navegador, confirme o dispositivo no navegador padrão. Se já estiver conectado lá, aprove o dispositivo e escolha **Abrir BabyTime**. Você também pode entrar diretamente no aplicativo. Em **Configurações → Gerenciamento de dispositivos**, consulte os dispositivos confiáveis e revogue o acesso quando quiser.

Abra **Mamadas → Notificação de mamada** no Android, selecione o bebê e ative a função. Autorize notificações se o Android pedir. Toque na notificação para voltar a Mamadas. Os PDFs são salvos em Downloads. No Android 13 ou superior, você pode selecionar o idioma do aplicativo nas configurações do Android. Use o menu do BabyTime para mudar o idioma do painel.

Em **Configurações**, altere a página inicial e a cor de destaque. Mamadas é a página inicial padrão. Em caso de interrupção da conexão, **Atualizar agora** recarrega a mesma página. [Configurações](../screenshots/settings.png) · [Cronômetro no navegador móvel](../screenshots/feeding-mobile.png)

## Instalar e testar

Instale o SDK do .NET 10 e o PostgreSQL. Crie um banco vazio e um usuário com permissão para criar e modificar tabelas. Copie a configuração de exemplo, indique a conexão PostgreSQL e preencha as duas contas com e-mails distintos e senhas de pelo menos 12 caracteres, incluindo maiúsculas, minúsculas, números e caracteres especiais. Defina `SeedCulture` como `pt-BR` para criar as tarefas de exemplo em português. O conteúdo já salvo mantém seu texto original.

```bash
cp BabyTime.Web/appsettings.example.json BabyTime.Web/appsettings.json
dotnet run --project BabyTime.Web --launch-profile http
```

Após a primeira inicialização, aplique este script para Compras e Fotos.

```bash
psql -h localhost -U babytime -d babytime -v ON_ERROR_STOP=1 \
  -f BabyTime.Web/Migrations/Scripts/20260523000000_AddPurchasesAndBabyPhotos.sql
```

Abra [a página de login local](http://localhost:5044/inloggen). Para uso compartilhado, use HTTPS. Guarde credenciais em variáveis de ambiente ou no arquivo local ignorado pelo Git, faça backup do banco, dos uploads e das chaves de proteção de dados e use `DataProtection:KeyPath` para escolher uma pasta persistente.

```bash
dotnet test BabyTime.Tests/BabyTime.Tests.csproj
```

Para incluir os testes de integração PostgreSQL, defina `BABYTIME_TEST_POSTGRES` com a conexão a um servidor de testes. O usuário precisa se conectar a `postgres` e criar bancos. Os testes criam e excluem seu próprio banco temporário.

## Compilar no Android

Você precisa de Bash, JDK 17, Android SDK Platform 36, D8/R8 e das ferramentas `aapt2`, `zipalign`, `apksigner` e `zip`. Defina `JAVA_HOME`, `ANDROID_JAR` e `R8_JAR`. O script também aceita caminhos explícitos em `AAPT2` e `ZIPALIGN`. Para usar seu servidor HTTPS, ajuste o domínio em `MainActivity.java`, `BrowserSignIn.java` e `FeedingNotification.java` antes de compilar.

```bash
bash BabyTime.Android/build.sh
apksigner sign --ks /path/to/your-keystore.jks \
  --out BabyTime.Android/build/BabyTime.apk \
  BabyTime.Android/build/BabyTime-unsigned.apk
apksigner verify BabyTime.Android/build/BabyTime.apk
```

Assine o APK com sua própria chave. Para atualizar uma instalação existente de `com.infamust.babytime`, mantenha a mesma chave e aumente `versionCode` no manifesto.

## Contribuir e licença

Abra uma issue com a versão e os passos para reproduzir o problema. Para enviar uma contribuição, faça um fork, crie uma branch a partir de `main`, faça uma alteração focada, rode os testes e abra um pull request. Descreva o que mudou e como verificou o resultado. Use dados fictícios em capturas da interface.

O uso de IA é permitido para código, testes, traduções e documentação. Revise e valide o resultado, respeite as licenças e mantenha credenciais e dados familiares fora dos prompts e das contribuições. O código do BabyTime está sob a [licença MIT](../../LICENSE). Bibliotecas e a fonte usada nos PDFs em chinês mantêm suas licenças próprias.

[Galeria completa](../screenshots/README.md) · [Folheto em português](BabyTime-overview.pdf)
