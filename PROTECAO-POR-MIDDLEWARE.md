# Protegendo dados na mesma rota com Middleware

Este documento explica, em prosa e passo a passo, como funciona a proteção de
dados deste projeto: a ideia de que **uma única rota** (`/products`) devolve
informações diferentes dependendo de o usuário estar logado ou não. Quem está
logado vê os preços; quem não está vê apenas os produtos. E o mais importante:
quem decide isso não é a tela, é a **própria API**, através de um **middleware**.

A leitura está pensada para alguém que nunca mexeu com middleware antes. Vamos
do conceito até o código.

---

## 1. O problema que estamos resolvendo

Imagine uma loja online. Na página inicial você quer mostrar a lista de
produtos para todo mundo — afinal, isso atrai visitantes. Mas o **preço** só
deve aparecer para quem fez login.

A tentação do iniciante é resolver isso no front-end: "se o usuário não estiver
logado, eu escondo o preço na tela". O problema é que isso **não protege nada**.
O preço continua sendo enviado pela API para o navegador; ele só está escondido
visualmente. Qualquer pessoa que abrir as ferramentas de desenvolvedor do
navegador (ou chamar a API diretamente) vê o valor.

A proteção de verdade tem que acontecer **no servidor**: o dado sensível só pode
sair da API se a pessoa tiver permissão. É exatamente isso que fazemos aqui.

---

## 2. O que é um middleware (a parte que confunde todo mundo)

Pense no atendimento de uma empresa. Antes da sua ligação chegar até a pessoa
certa, ela passa por uma recepcionista. A recepcionista não resolve o seu
problema — ela só te identifica, anota quem você é e te encaminha. A pessoa que
de fato te atende já recebe a informação de "quem é esse que está ligando".

Um **middleware** é essa recepcionista. Toda requisição que chega na API passa
por ele **antes** de chegar ao endpoint (a "pessoa que atende"). O middleware
pode olhar a requisição, fazer alguma verificação, anotar uma conclusão e então
deixar a requisição seguir adiante.

No nosso caso, o middleware faz uma única coisa:

> "Essa requisição trouxe um token válido? Sim ou não? Vou anotar essa resposta
> e deixar passar."

Ele **não** monta a resposta nem decide o que mostrar. Ele só **verifica e
anota**. Quem usa essa anotação para montar a resposta é o endpoint.

---

## 3. A "receita de bolo" — passo a passo

Esta é a sequência genérica. Vale para preço, para qualquer campo sensível, para
qualquer regra de "quem pode ver o quê".

### Passo 1 — O modelo sempre tem o dado completo

No servidor, o produto **sempre** tem preço. Não existe "produto sem preço" no
banco/memória. O preço existir ou não na resposta é uma decisão de **entrega**,
não de armazenamento.

```
Product { Id, Name, Price }   ← sempre completo, vive no servidor
```

### Passo 2 — O DTO permite esconder o dado

O DTO (o objeto que de fato viaja pela rede até o navegador) tem o preço
**anulável**. "Anulável" quer dizer que ele pode ser preenchido **ou** ficar
vazio (`null`). Esse `null` é o que permite "apagar" o preço na resposta sem
quebrar nada.

```
ProductDto { Id, Name, Price? }   ← Price? pode ser o valor real OU null
```

> Por que separar `Product` de `ProductDto`? Porque assim o dado sensível tem um
> "filtro" na saída. O modelo interno nunca vaza direto; ele é sempre convertido
> num DTO, e nessa conversão a gente decide o que entra.

### Passo 3 — O login entrega uma "chave"

Existe uma rota de login. Você manda usuário e senha; se estiverem certos, a API
te devolve um **token** — pense nele como uma pulseira de evento. A API guarda
quais pulseiras ela emitiu, para reconhecê-las depois.

```
POST /login  (usuário + senha)  →  devolve um token
```

### Passo 4 — O cliente apresenta a chave em toda visita

A partir daí, sempre que o navegador chama a API, ele envia o token junto, num
cabeçalho padrão chamado `Authorization`, no formato `Bearer <token>`. É como
mostrar a pulseira na entrada de cada área do evento.

```
GET /products
Authorization: Bearer 3b1f42acd46b...
```

Se a pessoa não está logada, simplesmente não há cabeçalho nenhum — ela chega
sem pulseira.

### Passo 5 — O middleware confere a chave (a verificação central)

Aqui está o coração de tudo. O middleware intercepta a requisição, olha o
cabeçalho `Authorization`, pergunta para a API "esse token é válido?" e **anota
a resposta** num espaço temporário daquela requisição
(`HttpContext.Items["IsAuthenticated"]`). Esse espaço dura só durante aquela
requisição e é visível para o endpoint que vem em seguida.

```
Middleware: token válido? → anota IsAuthenticated = true/false → deixa passar
```

### Passo 6 — O endpoint entrega o dado conforme a anotação

O endpoint `/products` lê a anotação que o middleware deixou. Se for `true`,
monta os DTOs **com** preço. Se for `false`, monta os DTOs **com preço `null`**.
Mesma rota, mesma lista de produtos — só muda se o campo preço vai preenchido ou
vazio.

```
Endpoint: IsAuthenticated? → preço real : null
```

E é só. O dado sensível **nunca sai** do servidor para quem não tem direito,
porque a decisão acontece na hora de montar a resposta, dentro da API.

---

## 4. O fluxo completo, do clique à tela

Juntando os seis passos numa história só:

**Visitante (sem login):**

1. O navegador abre `/` e pede `GET /products` sem cabeçalho de token.
2. O middleware olha, não acha token, anota `IsAuthenticated = false` e deixa passar.
3. O endpoint monta os produtos com `Price = null`.
4. A tela mostra os produtos com "— faça login —" no lugar do preço.

**Usuário logado:**

1. Ele vai em `/login`, manda `admin` / `123`.
2. A API confere, emite um token e devolve.
3. O navegador guarda o token e volta para `/`, agora pedindo `GET /products`
   com `Authorization: Bearer <token>`.
4. O middleware vê o token, confere que é válido, anota `IsAuthenticated = true`
   e deixa passar.
5. O endpoint monta os produtos com o preço real.
6. A tela mostra os preços.

Repare que **a mesma rota `/products` foi chamada nas duas histórias**. O que
mudou foi só a presença (ou não) de uma pulseira válida — e a verificação dela
ficou inteiramente do lado do servidor.

---

## 5. Resumo da arquitetura do projeto

O projeto é dividido em três partes, cada uma com uma responsabilidade clara.
Essa separação é proposital: cada peça sabe o mínimo necessário sobre as outras.

```
Middleware.slnx
└── src/
    ├── Core/      → a "linguagem comum": models e DTOs
    ├── Api/       → o servidor: login, produtos e o middleware
    └── Mockup/    → a interface: telas de login e de produtos (Blazor)
```

### Core — o vocabulário compartilhado

É um projeto de biblioteca, sem telas e sem servidor. Ele só define os
**formatos de dado** que a API e a tela usam para conversar:

- `Models/Product.cs` — o produto completo (sempre com preço).
- `Dtos/ProductDto.cs` — o produto que viaja pela rede (preço anulável).
- `Dtos/LoginRequest.cs` e `LoginResponse.cs` — o que entra e sai no login.

Tanto a API quanto o Mockup dependem do Core. Assim os dois falam exatamente a
mesma língua, sem duplicar definições.

### Api — onde a regra vive

É a Web API (roda em `http://localhost:5042`). É aqui que a proteção realmente
acontece:

- `Auth/TokenStore.cs` — confere usuário/senha (`admin` / `123`) e guarda em
  memória os tokens que emitiu.
- `Middleware/AuthCheckMiddleware.cs` — a recepcionista: verifica o token e
  anota `IsAuthenticated` na requisição.
- `Program.cs` — liga tudo: registra o middleware **antes** dos endpoints e
  define as rotas `/login` e `/products`.

### Mockup — a interface

É a aplicação Blazor WebAssembly (roda em `http://localhost:5140`). É a parte
que o usuário vê. Ela **não decide nada sobre segurança** — só apresenta o que a
API entregar:

- `Pages/Login.razor` — formulário de login; ao logar, guarda o token.
- `Pages/Home.razor` — a rota `/`, que lista os produtos e mostra (ou não) os
  preços conforme o que a API devolveu.
- `Services/AuthState.cs` — guarda o token na memória da aba e avisa as telas
  quando o login muda.

---

## 6. Por que essa abordagem é a correta

Vale fixar o princípio, porque ele se aplica a praticamente qualquer regra de
acesso, não só a preços:

- **A decisão de segurança fica no servidor**, nunca no front-end. A tela é só a
  vitrine; a API é o cofre.
- **O dado sensível não é enviado para quem não pode vê-lo.** Esconder na tela
  não basta — aqui o preço simplesmente não sai da API.
- **A verificação fica centralizada no middleware.** Se amanhã existirem dez
  rotas que precisam saber se o usuário está logado, todas se beneficiam da
  mesma anotação, sem repetir a lógica de checagem em cada uma.

---

## 7. Como rodar e ver funcionando

Abra dois terminais (a API precisa estar no ar para o Blazor consumir):

```powershell
# Terminal 1 — API
cd src/Api ; dotnet run --launch-profile http

# Terminal 2 — Mockup (abre o navegador)
cd src/Mockup ; dotnet run
```

Depois, em `http://localhost:5140`:

1. Em `/`, os produtos aparecem **sem preço** (você é visitante).
2. Vá em **Login** e entre com `admin` / `123`.
3. De volta em `/`, os **preços aparecem**.
4. Clique em **Sair** para voltar ao estado de visitante.

> Observação sobre as simplificações deste exemplo: o token é um identificador
> guardado em memória (não um JWT) e o Blazor o mantém só na memória da aba (sem
> `localStorage`), então atualizar a página com F5 desloga. Em um projeto real
> você trocaria por um token assinado (JWT) e por armazenamento persistente —
> mas a "receita" de proteção descrita aqui continua exatamente a mesma.
