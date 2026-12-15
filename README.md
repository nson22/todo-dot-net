# Todo API (.NET 10)

API REST para uma aplicação de tarefas (TODO) com ASP.NET Core, EF Core e SQLite.

## Regras de negócio

- O usuário pode **criar**, **editar**, **marcar como concluída** e **excluir** tarefas.
- Só é possível **excluir tarefas não concluídas**. Tentar excluir uma tarefa concluída retorna `409 Conflict`.
- Marcar como concluída é idempotente: repetir a chamada não altera a data de conclusão.

## Endpoints

| Método   | Rota                        | Descrição                                | Respostas          |
|----------|-----------------------------|------------------------------------------|--------------------|
| `GET`    | `/api/todos?completed=`     | Lista tarefas (filtro opcional)          | 200                |
| `GET`    | `/api/todos/{id}`           | Busca uma tarefa                         | 200, 404           |
| `POST`   | `/api/todos`                | Cria uma tarefa                          | 201, 400           |
| `PUT`    | `/api/todos/{id}`           | Edita título e descrição                 | 200, 400, 404      |
| `PATCH`  | `/api/todos/{id}/complete`  | Marca como concluída                     | 200, 404           |
| `DELETE` | `/api/todos/{id}`           | Exclui (apenas se não concluída)         | 204, 404, 409      |

Corpo de criação/edição:

```json
{ "title": "Estudar .NET", "description": "opcional" }
```

Erros seguem o padrão `ProblemDetails` (RFC 9457).

## Estrutura

```
TodoApi.slnx
src/TodoApi/
  Controllers/TodosController.cs   # endpoints HTTP
  Services/TodoService.cs          # casos de uso
  Domain/TodoItem.cs               # entidade e regras (CanBeDeleted, MarkAsCompleted)
  Data/TodoDbContext.cs            # EF Core
  Contracts/TodoContracts.cs       # DTOs de request/response
  TodoApi.http                     # requisições de exemplo
tests/TodoApi.Tests/
  Unit/TodoServiceTests.cs               # testes unitários do serviço (EF InMemory)
  Integration/TodoApiFactory.cs          # sobe a API em memória com SQLite temporário
  Integration/TodosEndpointsTests.cs     # testes HTTP dos endpoints
```

## Como rodar

Pré-requisito: [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet run --project src/TodoApi
```

Swagger UI: http://localhost:5080/swagger

O banco `todo.db` é criado automaticamente na primeira execução.

## Testes (xUnit)

```bash
dotnet test                                                     # todos
dotnet test --filter "FullyQualifiedName~TodoApi.Tests.Unit"         # só unitários
dotnet test --filter "FullyQualifiedName~TodoApi.Tests.Integration"  # só integração
```

Os testes de integração usam `WebApplicationFactory`: a API real sobe em memória e recebe
requisições HTTP. Cada teste tem um banco SQLite temporário próprio, apagado ao final.

## Docker

Não precisa do SDK do .NET instalado, só do Docker.

```bash
# Rodar a API (http://localhost:5080/swagger)
docker compose up -d --build

# Ver logs / parar
docker compose logs -f
docker compose down          # mantém os dados
docker compose down -v       # apaga também o volume com o banco

# Rodar os testes xUnit dentro do container
docker build --target test .
```

O banco SQLite fica no volume `todo-data` (montado em `/data`), então os dados sobrevivem a recriações do container.
