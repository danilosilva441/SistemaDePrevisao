# Previsão de Faturamento — DS SysTech

Aplicação **offline-first** para gestão operacional, acompanhamento de faturamento diário, projeção inteligente de metas mensais e controle de escalas de equipe, empacotada como **executável desktop nativo para Windows** com instalador próprio.

Desenvolvido com arquitetura **Backend Pesado, Frontend Leve**: toda regra de negócio, cálculo monetário, previsão estatística, controle de acesso e geração de relatórios roda exclusivamente na API em **.NET 8**, enquanto o frontend em **Angular + TailwindCSS** atua como interface reativa de exibição.

---

## Principais Funcionalidades

- **Dashboard Executivo Consolidado**
  - Seletor de competência (`ano/mês`) com recálculo dinâmico de metas, acumulado, saldo restante, média diária e projeção global.
  - Gráfico comparativo (**Meta × Acumulado × Projeção**) por operação usando **Chart.js**.
  - Rankings automáticos e clicáveis de **Destaques do Mês** (projeção $\ge 80\%$) e **Operações em Atenção** (projeção $< 80\%$).
  - Filtro por status (Ativas/Inativas), busca instantânea e modal de **Lançamento Rápido de Faturamento**.

- **Motor de Previsão Inteligente (`MotorPrevisaoService`)**
  - Projeção ponderada por recência (decaimento semanal) e sazonalidade por dia da semana operacional.
  - Detecção automática de tendência (`SUBINDO`, `ESTAVEL`, `CAINDO`) e nível de confiança (`BAIXA`, `MEDIA`, `ALTA`) conforme o histórico disponível.
  - Comparativo justo com o mês anterior (mesmo recorte de dias no mês em andamento ou mês fechado para competências anteriores).

- **Gestão de Operações e Faturamento Diário**
  - Cadastro, desativação e reativação de unidades sem perda de histórico.
  - Definição de meta mensal individual por competência e configuração de dias/horários de funcionamento.
  - Registro e estorno de lançamentos parciais diários com gráfico de evolução acumulada.

- **Gestão de Escalas**
  - Controle de funcionários por operação, tipos de escala, turnos, folgas e registro de ausências.

- **Relatórios e Backup Seguro**
  - Exportação de relatório mensal em **CSV (UTF-8 com BOM e separador `;`)**, pronto para abrir no Excel em português e protegido contra *CSV Injection*.
  - Backup diário automático do banco SQLite (modo WAL) e download sob demanda pelo menu do usuário.

- **Distribuição Desktop Offline (Windows)**
  - Executável único (`self-contained`, modo `WinExe` sem janela de console) que serve o Angular localmente em `http://127.0.0.1:5005` e abre o navegador padrão automaticamente.
  - Detecção de instância ativa (evita erro de porta ocupada em cliques duplicados) e sistema local de ativação por licença.

---

## Arquitetura e Decisões Técnicas

```text
┌────────────────────────────────────────────────────────────────┐
│                  Windows Desktop (Localhost)                   │
│                                                                │
│   Navegador (Angular SPA + TailwindCSS + Chart.js)             │
│                       │ HTTP / JWT                             │
│                       ▼                                        │
│   PrevisaoFaturamento.Api (.NET 8 — Kestrel :5005)             │
│     ├── Servindo arquivos estáticos (wwwroot/)                 │
│     ├── LicencaMiddleware + Rate Limiter + JWT                 │
│     ├── Application (UseCases + MotorPrevisaoService)          │
│     ├── Domain (Entidades + Value Object Dinheiro em centavos) │
│     └── Infrastructure (EF Core + SQLite em modo WAL)          │
│                       │                                        │
│                       ▼                                        │
│   %LocalAppData%\DSSysTech\PrevisaoFaturamento\                │
│     ├── previsao.db  |  jwt.key  |  licenca.key                │
│     ├── backups\     |  logs\                                  │
└────────────────────────────────────────────────────────────────┘
```

- **Precisão Monetária:** valores financeiros são modelados com o Value Object `Dinheiro` (cálculos em centavos inteiros e `decimal`), evitando erros de arredondamento de ponto flutuante.
- **Segurança por Design:** autenticação via JWT com chave gerada localmente por máquina em produção (`jwt.key`), isolamento de dados por gestor (prevenção contra IDOR), Rate Limiting e respostas de erro padronizadas com `ProblemDetails` (RFC 7807).
- **Separação entre Programa e Dados:** o executável e o frontend ficam isolados da pasta de dados (`%LocalAppData%\DSSysTech\PrevisaoFaturamento`), permitindo atualizar ou desinstalar o software sem risco de apagar o banco de dados, backups ou licença.

---

## Stack Tecnológica

| Camada | Tecnologias |
| :--- | :--- |
| **Backend** | C#, .NET 8, ASP.NET Core Web API, Entity Framework Core, Clean Architecture |
| **Banco de Dados** | SQLite (modo WAL) |
| **Frontend** | Angular (Standalone Components + Signals), TypeScript, TailwindCSS, Chart.js |
| **Empacotamento** | `dotnet publish` (`win-x64`, `PublishSingleFile`, `WinExe`), PowerShell, Inno Setup 7 |

---

## Estrutura do Repositório

```text
SistemaDePrevisao/
├── assets/                          # Logo SVG e ícone multi-resolução (.ico)
├── backend/
│   └── src/
│       ├── PrevisaoFaturamento.Domain/          # Entidades, Value Objects e contratos
│       ├── PrevisaoFaturamento.Application/     # UseCases, DTOs e MotorPrevisaoService
│       ├── PrevisaoFaturamento.Infrastructure/  # EF Core, repositórios e SQLite
│       └── PrevisaoFaturamento.Api/             # Controllers, Auth, Licenciamento e CSV
├── frontend/                        # Aplicação SPA em Angular + TailwindCSS
├── build-windows.ps1                # Script automatizado de build + instalador
├── gerar-icone.ps1                  # Gerador do app.ico multi-resolução (Windows)
└── installer.iss                    # Script do instalador Inno Setup
```

---

## Executando em Desenvolvimento

### Pré-requisitos
- .NET 8 SDK
- Node.js (LTS) e npm

### 1. Subir a API (.NET 8)

```bash
cd backend
dotnet restore
dotnet run --project src/PrevisaoFaturamento.Api
```

A API sobe em `http://127.0.0.1:5005` e a documentação Swagger fica disponível em `http://127.0.0.1:5005/swagger`.

### 2. Subir o Frontend (Angular)

Em outro terminal:

```bash
cd frontend
npm install
npm start
```

---

## Gerando o Executável e Instalador (Windows)

### Pré-requisitos adicionais
- Inno Setup 6 ou 7 instalado no Windows (`ISCC.exe`).

### Build completo em um comando

Na raiz do projeto, via PowerShell:

```powershell
# (Opcional) Regera o assets\app.ico a partir do script vetorial
powershell -ExecutionPolicy Bypass -File .\gerar-icone.ps1

# Compila o Angular, integra no wwwroot, publica o .NET 8 (WinExe) e gera o instalador
powershell -ExecutionPolicy Bypass -File .\build-windows.ps1
```

Ao final do processo, o instalador único será gerado em:

```text
dist-installer\Instalador-PrevisaoFaturamento-v1.0.0.exe
```

O instalador configura o sistema em `%LocalAppData%\Programs\DSSysTech\PrevisaoFaturamento` (sem exigir privilégios de administrador), cria os atalhos no Menu Iniciar e na Área de Trabalho e preserva integralmente o banco de dados do usuário em futuras atualizações.

---

## Autor

Desenvolvido por **Danilo Silva — DS SysTech**  
GitHub: [@danilosilva441](https://github.com/danilosilva441)