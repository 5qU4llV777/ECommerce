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
