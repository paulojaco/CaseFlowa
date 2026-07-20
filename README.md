# OrderSystem

Sistema de roteamento de ordens financeiras usando o protocolo **FIX 4.4** (QuickFix/n).

## Aplicações

| Projeto | Tipo | Porta |
|---------|------|-------|
| `OrderAccumulator` | Console App — FIX Acceptor | `5001` (FIX) |
| `OrderGenerator` (API) | ASP.NET Core Web API — FIX Initiator | `5197` (HTTP) |
| `OrderGenerator.Frontend` | React + Vite (TypeScript) | `5173` (HTTP) |

## Arquitetura

```
[Browser] → [Vite Frontend :5173]
                    ↓ HTTP POST /api/orders
            [OrderGenerator API :5197]
                    ↓ FIX 4.4 NewOrderSingle
            [OrderAccumulator :5001]
                    ↓ FIX 4.4 ExecutionReport (Accepted / Rejected)
            [OrderGenerator API]
                    ↓ HTTP 200 JSON
            [Browser]
```

## Regras de Negócio

- Símbolos aceitos: `PETR4`, `VALE3`, `VIIA4`
- Lado: `Buy` (aumenta exposição) | `Sell` (diminui exposição)
- Quantidade: inteiro positivo, menor que `100.000`
- Preço: decimal múltiplo de `R$0.01`, menor que `R$1.000`
- **Limite de exposição por símbolo: `|exposição| ≤ R$ 100.000.000`**
  - Ordens que ultrapassariam o limite são respondidas com `ExecType = Rejected`
  - Ordens aceitas recebem `ExecType = New` e são computadas no acumulador

## Como executar

**Pré-requisitos:** .NET 8 SDK, Node.js 18+

```bash
# 1. OrderAccumulator (inicie primeiro — é o acceptor FIX)
cd OrderSystem/OrderAccumulator
dotnet run

# 2. OrderGenerator API
cd OrderSystem/OrderGenerator
dotnet run

# 3. Frontend
cd OrderSystem/OrderGenerator.Frontend
npm install
npm run dev
# Acesse: http://localhost:5173
```

## Testes

```bash
cd OrderSystem
dotnet test
```

**33 testes unitários** cobrindo:
- `ExposureService` — aceitação, rejeição, boundary, ordens mistas, isolamento por símbolo
- `MultipleOfAttribute` — validação de casas decimais
- `OrderRequest` — validação completa de todas as anotações do model

## Stack

- **Backend:** C# / .NET 8, ASP.NET Core, QuickFix/n 1.14.1, xUnit
- **Frontend:** React 18, TypeScript, Vite, Lucide Icons
