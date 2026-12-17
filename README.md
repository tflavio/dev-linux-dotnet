# People API .NET 10 + Docker + SQLite

## Descrição
API REST desenvolvida com .NET 10 que armazena pessoas em um banco de dados SQLite embutido. A API roda dentro de uma imagem Docker e expõe endpoints para listar, consultar, inserir e atualizar registros.

## Tecnologias
- .NET 10
- Microsoft.Data.Sqlite
- Docker
- SQLite

## Recursos
- Listar todas as pessoas (`GET /pessoas`)
- Consultar uma pessoa pelo ID (`GET /pessoas/{id}`)
- Inserir uma nova pessoa (`POST /pessoas`)
- Atualizar uma pessoa (`PUT /pessoas/{id}`)
- Validação de dados obrigatórios e formato de e-mail
- Banco de dados SQLite com 4 pessoas de exemplo (caso tabela vazia)

## Rotas da API

| Método | Endpoint | Descrição |
|---|---|---|
| `GET` | `/pessoas` | Retorna a lista completa de pessoas |
| `GET` | `/pessoas/{id:long}` | Retorna uma pessoa específica pelo ID |
| `POST` | `/pessoas` | Cria uma nova pessoa. Corpo JSON: `{ "nome", "sobrenome", "dataNascimento", "email" }` |
| `PUT` | `/pessoas/{id:long}` | Atualiza uma pessoa existente. Retorna 404 se o ID não existir. |

## Corpo da requisição (POST / PUT)
```json
{
  "nome": "João",
  "sobrenome": "Silva",
  "dataNascimento": "1990-05-12",
  "email": "joao.silva@example.com"
}
```

## Exemplos com curl

Listar pessoas:
```bash
curl http://localhost:8080/pessoas
```

Criar pessoa:
```bash
curl -X POST http://localhost:8080/pessoas \
  -H "Content-Type: application/json" \
  -d '{"nome":"Maria","sobrenome":"Oliveira","dataNascimento":"1992-11-03","email":"maria.oliveira@example.com"}'
```

Buscar pessoa por ID:
```bash
curl http://localhost:8080/pessoas/2
```