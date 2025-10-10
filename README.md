# 📚 Documentação Completa - E-commerce Microservices<br>

## 🚀 Visão Geral do Sistema

Sistema de e-commerce com arquitetura de microserviços contendo:

CatalogService: Gerenciamento de produtos e estoque

SalesService: Processamento de pedidos e vendas

ApiGateway: Roteamento e autenticação centralizada

RabbitMQ: Mensageria para comunicação assíncrona

____________________________________________________________________
## 📋 Pré-requisitos  

Docker & Docker Compose

.NET 9 SDK (opcional para desenvolvimento)

curl ou Postman para testes ou Swagger
____________________________________________________________________
## 🐳 Inicialização com Docker Compose

1. Execute o Docker Compose
   
Subir todos os serviços

``docker-compose up --build``

Verificar status dos containers

``docker-compose ps``

Logs em tempo real

``docker-compose logs -f``

![Docker rodando](./Assets/images/docker%20running.png)
______________________________________________________________________
## 📚 Documentação Completa - Testes via Swagger UI

🚀 Acesso aos Swaggers

🔗 URLs dos Serviços:

| Serviço | URL Swagger | Porta Direct |
|---------|-------------|--------------|
| CatalogService | http://localhost:5000/swagger/index.html | 5000 |
| SalesService | http://localhost:5001/swagger/index.html | 5001 |
| API Gateway | http://localhost:5002/swagger/index.html | 5002 |
| RabbitMQ | http://localhost:15672 | 15672 |


## 🔐 CONFIGURAÇÃO DE AUTENTICAÇÃO NO SWAGGER
Passo 1: Obter Token JWT
No CatalogService Swagger (http://localhost:5000/swagger/index.html):

1. Expanda o endpoint: POST /api/Auth/login

2. Clique em "Try it out"

3. Cole o JSON:

```json
{
  "email": "admin@catalog.com",
  "password": "Admin123!"
}
```
4. Clique em "Execute"

5. Copie o token da resposta

![Swagger CatalogService token](./Assets/images/swaggercatalog.png)

Passo 2: Configurar Autenticação

Ícone de Cadeado:  Na parte superior do lado direito


Digite: Bearer seu_token_jwt

Clique em "Authorize"

![Jwttoken Authorize](./Assets/images/jwttoken.png)
___________________________________________________________________________
## 🛍️ TESTES NO CATALOGSERVICE SWAGGER

1. Health Check (Público)
   
```Endpoint: GET /health```

Clique: "Try it out" → "Execute"

Resultado Esperado: Status 200

2. Listar Produtos (Público)
   
```Endpoint: GET /api/Catalog/products```

Clique: "Try it out" → "Execute"

Verifique: Lista de produtos retornada

3. Criar Produto (Autenticado)
   
```Endpoint: POST /api/Catalog```

Configure autenticação primeiro (Passo 2 acima)

Clique: "Try it out"

Cole o JSON:

```json
{
  "id": 0,
  "name": "iPhone 15 Pro",
  "description": "Smartphone Apple 128GB",
  "price": 8999.99,
  "stock": 100
}
```
Clique: "Execute"

Resultado Esperado: Status 201 Created

4. Buscar Produto por ID
   
```Endpoint: GET /api/Catalog/{id}```

Clique: "Try it out"

Preencha: id = 1

Clique: "Execute"

![produto cadastrado](./Assets/images/produtocadastrado.png)
![produto buscado por id](./Assets/images/produtoporid.png)

________________________________________________________________________
## 💰 TESTES NO SALESSERVICE SWAGGER 
1. Health Check (Público)
   
```Endpoint: GET /health```

URL: http://localhost:5001/swagger

Teste: "Try it out" → "Execute"

2. Criar Pedido (Autenticado)
   
```Endpoint: POST /api/orders```

Configure autenticação no SalesService Swagger

Clique: "Try it out"

Cole o JSON:

```json
{
  "customerId": "0",
  "customerName": "Maria Santos",
  "customerEmail": "user@example.com",
  "items": [
    {
      "productId": "1",
      "productName": "iPhone 15 Pro",
      "quantity": 1,
      "unitPrice": 8999.99
    }
  ]
}
```
Clique: "Execute"

Resultado Esperado: Status 201 com dados do pedido

3. Consultar Pedido por ID
   
```Endpoint: GET /api/orders/{id}```

Preencha: id = 1

Execute: Para ver o pedido criado

4. Listar Todos os Pedidos (Admin)
   
```Endpoint: GET /api/orders```

Execute: Retorna lista de todos os pedidos


[![Assistir Vídeo - E-Commerce Microservices](https://img.youtube.com/vi/OpJxDIWcKAg/0.jpg)](https://www.youtube.com/watch?v=OpJxDIWcKAg)

*Clique na imagem para assistir ao vídeo*



   
