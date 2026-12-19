# Azov Optimizer

Utilitário de monitoramento e otimização de memória para Windows x64, escrito em C# com WPF.

![Painel do Azov Optimizer com gráfico de RAM e controles de otimização](docs/painel.png)

## Download

Baixe `AzovOptimizer-v1.0.0-windows-x64.zip` em [Releases](../../releases/latest), extraia o ZIP e execute `AzovOptimizer.exe`. O app é portátil e usa o .NET Framework disponível no Windows 10 e 11 x64.

## Como funciona

- O painel mostra RAM em uso e disponível, histórico de 60 segundos e uso de CPU.
- O modo automático verifica as condições a cada cinco segundos. Você pode definir um limite de uso de RAM e esperar até que o uso da CPU fique abaixo de 20%.
- **Limpar agora** solicita ao Windows a redução do conjunto de trabalho de processos ociosos em segundo plano da sua conta. Serviços e o app em foco ficam fora da seleção.
- O histórico mostra a variação de RAM disponível do sistema antes e depois da operação. Essa medida varia com a atividade de outros aplicativos.
- É possível iniciar junto com o Windows pela opção no painel. Minimize para continuar na bandeja ou feche a janela para encerrar.

O app usa [EmptyWorkingSet](https://learn.microsoft.com/windows/win32/api/psapi/nf-psapi-emptyworkingset). Páginas removidas podem voltar à RAM quando um processo precisar delas, e aplicativos podem demorar mais para responder ao serem retomados.

## Compilar

Execute `build.cmd` na raiz do projeto em um Windows x64 com .NET Framework 4.x e WPF. O executável será criado em `dist\AzovOptimizer.exe`. A compilação não requer pacotes NuGet.

- `src/Azov.cs` contém o painel, a bandeja, o temporizador e as preferências.
- `src/Memoria.cs` contém as chamadas ao Windows e a seleção de processos.
- `src/Painel.xaml` define o layout e o tema.

## Acompanhar e contribuir

Use **Watch → Custom → Releases** para acompanhar novas versões. Abra uma [issue](../../issues) para relatar problemas ou sugerir melhorias. Contribuições por pull request são bem-vindas.

Distribuído sob a [licença MIT](LICENSE).
