# Disparador Agendado

![.NET 10](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)
![Angular](https://img.shields.io/badge/Angular-DD0031?style=for-the-badge&logo=angular&logoColor=white)
![TypeScript](https://img.shields.io/badge/TypeScript-3178C6?style=for-the-badge&logo=typescript&logoColor=white)
![SQLite](https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white)

Projeto criado com o objetivo de servir como **prática de estudos e aperfeiçoamento** de arquitetura de software, desenvolvimento fullstack e boas práticas de programação.

A aplicação permite agendar URLs para receberem requisições HTTP periódicas em ciclos configuráveis (**5, 10, 15, 25, 30 ou 60 minutos**), mantendo sites e aplicações web sempre ativos com acompanhamento de status HTTP, latência e contagem regressiva em tempo real.

## Demonstração ao Vivo

A aplicação está publicada e pode ser testada diretamente através do link abaixo:
**[Acessar Disparador Agendado](https://disparador-agendado.runasp.net/)**

## Tecnologias e Arquitetura

Este projeto foi construído pensando na separação de responsabilidades, código limpo, DRY e manutenibilidade.

### Backend (.NET 10)
- **C# / .NET 10**: Utilizando recursos modernos e **Minimal APIs** para alta performance.
- **Camadas Desacopladas**: Organização em `Entities`, `DTOs`, `Repositories`, `Services`, `Workers`, `Data` e `Endpoints`, mantendo regras de negócio isoladas da camada HTTP e da persistência.
- **Entity Framework Core (EF Core)**: ORM utilizado para a persistência dos dados seguindo as práticas de **Fluent API** ao invés de Data Annotations, com índice único para bloqueio de URLs duplicadas.
- **Banco de Dados**: SQLite (em modo WAL) para persistir os sites agendados e o ciclo configurado.
- **Execução Automática**: `BackgroundService` interno com `PeriodicTimer`, coordenador contra concorrência e endpoint `POST /api/disparos/executar` protegido por chave (`X-Chave-Cron`) para acionamento 24/7 via **GitHub Actions**.

### Frontend (Angular)
- **Angular**: Framework para construção da interface em formato Single Page Application (SPA) com componentes Standalone e Signals.
- **TypeScript**: Tipagem estática e validação canônica de URLs na camada visual.
- **Design Responsivo e Temas**: Interface limpa em desktop e mobile com alternância entre modo claro e escuro, seletor de ciclo e controles individuais por site (disparar agora, pausar/retomar e remover com desfazer).

## Como rodar o projeto localmente

### Pré-requisitos
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js e NPM](https://nodejs.org/en/)
- [Angular CLI](https://angular.io/cli) (opcional)

### Rodando o Backend (API)
1. Navegue até a pasta do backend:
   ```bash
   cd DisparadorAgendado.Api
   ```
2. Restaure as dependências e rode o projeto:
   ```bash
   dotnet restore
   dotnet run
   ```
   A API estará disponível em `http://localhost:5180/`.

### Rodando o Frontend (Web)
1. Navegue até a pasta do frontend:
   ```bash
   cd DisparadorAgendado.Web
   ```
2. Instale as dependências:
   ```bash
   npm install
   ```
3. Suba o servidor de desenvolvimento:
   ```bash
   npm start
   ```
   A aplicação estará disponível em `http://localhost:4200/`.

## Agendamento 24/7 com GitHub Actions

O workflow `.github/workflows/disparo-agendado.yml` aciona a API periodicamente para manter os disparos ativos mesmo sem navegador aberto. Para ativá-lo no repositório, configure dois secrets em **Settings → Secrets and variables → Actions**:
- `DISPARADOR_API_URL`: URL base da API publicada.
- `DISPARADOR_CRON_KEY`: mesma chave configurada em `ConfiguracaoCron:ChaveSecreta` no servidor.
