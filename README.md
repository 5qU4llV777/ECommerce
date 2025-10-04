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


   
