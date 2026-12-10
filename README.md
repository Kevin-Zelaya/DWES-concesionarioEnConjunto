# 🚗 API de Alquiler de Vehículos — Concesionario API

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat&logo=dotnet)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-Relacional-336791?style=flat&logo=postgresql)
![Redis](https://img.shields.io/badge/Redis-Cach%C3%A9-DC382D?style=flat&logo=redis)
![Apache Cassandra](https://img.shields.io/badge/Cassandra-Anal%C3%ADtica-1287B1?style=flat&logo=apachecassandra)
![SignalR & GraphQL](https://img.shields.io/badge/SignalR%20%7C%20GraphQL-Tiempo%20Real%20%26%20Admin-E10098?style=flat)

Sistema integral de gestión de alquiler de vehículos desarrollado en **ASP.NET Core (.NET 10)** para la asignatura **Desarrollo Web en Entorno Servidor (2º DAW — IES Luis Vives de Leganés, curso 2026-2027)**.

---

## 📋 ¿Qué hace la aplicación?

La API digitaliza la operativa completa de una empresa de alquiler de vehículos con oficina única, sustituyendo la gestión manual por un backend robusto consumible desde web, móvil y terminales de oficina:

* **Gestión de Flota y Catálogo:** Control de vehículos con ID corto de 11 caracteres, validación de matrículas españolas (`1234BCD`), doble clasificación (**código ACRISS** de 4 letras y **Categoría** de negocio), galería de imágenes en almacenamiento local y gestión de marcas y concesionarios.
* **Motor de Disponibilidad y Reservas:** Búsqueda de disponibilidad por fechas y categoría o matrícula concreta. Creación de reservas con desglose en líneas (`Vehículo`, `Póliza`, `Extra` y `Recargo` del 25% para conductores menores de 25 años) y máquina de estados auditada (`Pendiente`, `Confirmada`, `EnCurso`, `Finalizada`, `Caducada`, `Cancelada`, `NoPresentado`).
* **Pasarela de Pago Segura:** Validación de tarjetas de crédito mediante el **algoritmo de Luhn**, almacenamiento cifrado del número de tarjeta (sin guardar nunca el CVC) y gestión de reembolsos.
* **Taller y Mantenimiento:** Apertura y cierre de partes de reparación exclusivos para trabajadores de tipo `Mecanico`, bloqueando la entrada a taller si existen reservas vivas sin resolver (`409 Conflict`).
* **Comunicación y Automatización:** Cola asíncrona en segundo plano para el envío de correos electrónicos tolerante a fallos SMTP, notificaciones en tiempo real vía **SignalR** para el personal de oficina y tareas programadas (caducidad automática a los 30 minutos sin pago y agregación nocturna de estadísticas).
* **Facturación y Analítica:** Generación de facturas fiscales en **PDF** bajo demanda, panel de consultas de administración de solo lectura en **GraphQL** y estadísticas precalculadas en **Apache Cassandra**.

---

## 🚀 Instalación y Ejecución en Desarrollo

### Prerrequisitos
* [.NET 10 SDK](https://dotnet.microsoft.com/)
* [Docker y Docker Compose](https://www.docker.com/)

### Pasos para arrancar el proyecto

1. **Descargar y descomprimir el proyecto:**
   Descarga el archivo `.zip` del repositorio (o clónalo) y accede a la carpeta del proyecto API:
   ```bash
   unzip DWES-concesionarioEnConjunto.zip
   cd DWES-concesionarioEnConjunto/APIAlquilerVehiculos
   ```

2. **Levantar la infraestructura con Docker Compose:**
   Ejecuta el siguiente comando para iniciar en segundo plano **PostgreSQL**, **Redis**, **Apache Cassandra** y el servidor de correo local de desarrollo:
   ```bash
   docker compose up -d
   ```

3. **Ejecutar la aplicación:**
   Una vez que los contenedores estén saludables, arranca la API (las migraciones de EF Core, inicialización de tablas en Cassandra y datos semilla se ejecutan automáticamente al arrancar):
   ```bash
   dotnet run
   ```

4. **Acceso a los endpoints principales:**
   * **Documentación interactiva (Swagger / OpenAPI):** `http://localhost:5017/swagger`
   * **Panel de consultas de administración (GraphQL):** `http://localhost:5017/graphql`

---

## 🧪 Pruebas Automatizadas y Colección Bruno

* **Tests Unitarios y de Integración:**
  ```bash
  dotnet test
  ```
  Incluye pruebas aisladas para validadores (DNI, NIE, Pasaporte MRZ, Matrícula, Luhn y Fechas), cálculo de líneas de reserva, permisos (`401`/`403`) y pruebas de integración reales verificando la **concurrencia de reservas simultáneas (RF-30)** y la **caducidad concurrente con cobro (CU-10)**.
* **Colección de Bruno:** Disponible en la carpeta `/docs/bruno` (o directorio de pruebas E2E del repositorio) con los flujos completos de casos de uso (`CU-01` a `CU-26`) y la batería de validación de matriz de permisos.

---

## 👥 Organización del Equipo y Gestión del Proyecto

* **Tablero Kanban (Trello):** [Proyecto Gestión Concesionario](https://trello.com/b/rbCOBDDG/proyecto-gestionconcesionario)
* **Metodología:** Flujo **GitFlow** con ramas `main`, `develop` y ramas `feature/*` por bloque funcional.

### Reparto de Trabajo
> **Nota metodológica:** Toda la fase inicial de **análisis, diseño del modelo entidad-relación, definición de enums/constantes, arquitectura políglota y contratos de DTOs** se realizó de forma **conjunta por todo el equipo**. La implementación de código se dividió por bloques independientes e interconectados:

| Integrante | Rol / Bloque Asignado | Responsabilidades Principales en Código |
| :--- | :--- | :--- |
| **Kevin** | **Jefe de Proyecto · Núcleo de Reservas** | `ReservaController` y `ReservaService`, `LineaReservaFactory`, motor de disponibilidad, máquina de estados, pagos (`PagoController`), control de concurrencia y generación de factura PDF. |
| **Marcos** | **Seguridad (Conjunto) y Clientes** | Diseño e implementación de `AuthController` / JWT junto a Nico; CRUD de `ClienteController`, validadores de identidad (DNI, NIE, Pasaporte MRZ) y regla de conductor joven. |
| **Nico** | **Seguridad (Conjunto) y Trabajadores** | Diseño e implementación de `AuthController` / JWT junto a Marcos; CRUD de `TrabajadorController`, oficina única, asignación de responsable y control de bajas seguras. |
| **Sergio** | **Storage y Analítica NoSQL** | Gestión de álbumes e imágenes de vehículos (`StorageService`, `Album`, `Imagen`) y persistencia/consultas de métricas de negocio en **Apache Cassandra** (`EstadisticasController`). |
| **Aitor** | **Notificaciones Email y Taller** | Sistema de correo asíncrono tolerante a fallos (`EmailQueue` + `BackgroundService`) y gestión de taller (`TallerController`, apertura/cierre de partes de mecánico y bloqueo RF-07). |
| **Jesús** | **Rendimiento y Caché Distribuida** | Configuración e integración de **Redis** (`RedisConnectionConfig`), estrategia *cache-aside* en consultas de flota/disponibilidad e invalidación tras cambios de estado. |

---

## 🧠 Decisiones Técnicas y de Arquitectura

### 1. Modelo de Identidad, Usuarios y Perfiles (ASP.NET Core Identity + JWT)

Antes de implementar los CRUD de personas, definimos cómo se relacionan las entidades de negocio (`Trabajador` y `Cliente`) con la seguridad del sistema:

* **¿El trabajador y el cliente son usuarios del sistema?**
  **Sí.** En nuestro modelo, el usuario de autenticación (`Usuario` / Identity) y la entidad de dominio (`Cliente` o `Trabajador`) están separados pero vinculados directamente mediante su identificador (`UsuarioId`).
  * Al dar de alta un **Cliente**, se crea su cuenta de usuario asociada con el rol `Cliente`, vinculando ambos registros mediante su ID.
  * Al dar de alta un **Trabajador**, se crea su cuenta de usuario vinculada por ID y se le asigna su rol operativo (`Operaciones` o `Mecanico`), pudiendo además promocionarse o asignarse opcionalmente como `Responsable` de la oficina única.
  * Esta separación permite mantener todo el histórico transaccional (reservas, partes, facturas) intacto tras una baja lógica (`Activo = false`), bloqueando únicamente el inicio de sesión en Identity sin romper claves foráneas.

* **Decisiones sobre la estructura de seguridad:**

| Pieza | Decisión Tomada y Justificación |
| :--- | :--- |
| **Roles y Políticas** | Los cinco perfiles definidos en **RF-46** se implementan mediante **Roles de Identity** combinados con **Políticas de Autorización** (`[Authorize(Roles = "...")]`):<br>1. **Público:** Acceso anónimo a catálogo, valoraciones, disponibilidad y registro.<br>2. **Cliente:** Gestión de su perfil, creación/pago/cancelación de sus reservas, descarga de sus facturas y valoraciones.<br>3. **Trabajador (`Operaciones` / `Mecanico`):** Gestión operativa de reservas, recogidas/devoluciones, partes de taller (exclusivo `Mecanico`) y suscripción al Hub SignalR.<br>4. **Responsable:** Permisos ampliados sobre excepciones (reembolsos fallidos, penalizaciones), supervisión y acceso a estadísticas y facturas.<br>5. **Administrador:** Control total de usuarios, roles, catálogos globales (marcas, concesionarios, pólizas, extras), flota y consultas GraphQL. |
| **Endpoint de Identificación** | `POST /api/auth/login` (y `POST /api/auth/signup` para registro de clientes). Recibe credenciales (`Email` y `Password`), valida que el usuario y su perfil asociado estén activos (`Activo == true`) y emite un **token JWT** firmado con los claims de `Id`, `Email` y `Role`. Se eligió JWT frente a cookies por ser *stateless* y compatible con web, móvil y SignalR. |
| **Semilla de Usuarios (RI-03)** | `InitializeDb` siembra automáticamente al arrancar al menos un usuario activo por cada perfil (`Admin`, `Responsable`, `Operaciones`, `Mecanico` y `Cliente`), vinculados a sus respectivos registros de trabajador/cliente para permitir pruebas inmediatas en Swagger y Bruno. |
| **Endpoints de Administración** | `UsuarioController` (`/api/usuarios`) permite al perfil `Administrador` crear, consultar, modificar roles y desactivar cuentas de usuario, separando la gestión de credenciales de los datos personales del trabajador o cliente. |
| **Matriz de Permisos** | Documentada en `/docs` y verificada en Bruno comprobando que peticiones sin token devuelven `401 Unauthorized`, peticiones con rol insuficiente devuelven `403 Forbidden` y los endpoints públicos responden sin autenticación. |

---

### 2. Persistencia Políglota: ¿Por qué PostgreSQL, Redis y Cassandra?

Cada motor de datos cumple un rol especializado según la naturaleza del dato y los requisitos del negocio:

* **PostgreSQL (Base de Datos Relacional Transaccional):**
  * **Uso:** Núcleo transaccional del sistema (vehículos, reservas, líneas de reserva, pagos, clientes, trabajadores, oficina, partes de taller y usuarios).
  * **Justificación:** Exige integridad referencial estricta, transacciones **ACID** para evitar reservas duplicadas o cobros inconsistentes y soporte nativo para restricciones de integridad y concurrencia en esquema.

* **Redis (Caché Distribuida en Memoria):**
  * **Uso:** Almacenamiento temporal de consultas de alta lectura como el listado de catálogo y los cálculos de disponibilidad por rango de fechas (`RNF-02`).
  * **Justificación:** Reduce la latencia de las búsquedas por debajo de 1 segundo evitando consultas repetitivas y problemas $N+1$ sobre PostgreSQL. Se aplica invalidación activa cada vez que se crea, cancela, modifica o caduca una reserva, o cuando un vehículo entra/sale de taller (`CU-15`). Por seguridad (`RF-22`), **nunca** se almacenan datos de pagos ni tarjetas en Redis.

* **Apache Cassandra (Base de Datos NoSQL Orientada a Columnas):**
  * **Uso:** Registro inmutable de eventos de negocio (`ReservaEvento`) y tablas de estadísticas precalculadas (`RF-43` a `RF-45`).
  * **Justificación:** Diseñada bajo el enfoque **Query-Driven Design** (tablas modeladas a partir de las preguntas de negocio: modelo más reservado, póliza más contratada, categoría por mes y ocupación). Ofrece altísima velocidad de escritura para eventos y lecturas instantáneas de métricas agregadas mediante tarea nocturna idempotente (`CU-16`), sin penalizar el rendimiento transaccional de PostgreSQL.

---

### 3. Estrategia de Control de Concurrencia (RNF-01 / RF-30)

Dada la cantidad de entidades y relaciones del sistema (vehículos, reservas, líneas, pagos, partes de taller y estados sincronizados), no todas las operaciones presentan el mismo nivel de contención ni requieren el mismo mecanismo de bloqueo:

1. **Enfoque Híbrido (Bloqueo Transaccional + Restricción en Base de Datos para Puntos Críticos):**
   * **Alta de Reservas (`RF-30`) y Procesamiento de Pagos (`CU-20`):** Son las operaciones de máxima contención donde dos peticiones simultáneas pueden competir por el último vehículo disponible o intentar cobrar dos veces la misma reserva. Se resuelven mediante **transacciones atómicas en `UnitOfWork` con aislamiento estricto / bloqueo pesimista** sobre el recurso implicado, respaldadas por **restricciones declarativas en PostgreSQL** que impiden a nivel de esquema que existan dos reservas activas solapadas para el mismo vehículo o más de un pago `Aprobado` por reserva. El hilo ganador obtiene `201 Created` y el perdedor recibe `409 Conflict` con vehículos alternativos disponibles.
   * **Operaciones de Baja Contención (Catálogos, Perfiles, Actualización de Datos):** Se gestionan mediante el seguimiento estándar de **Entity Framework Core** y validación de estado en la capa de servicio, evitando bloqueos innecesarios en tablas donde la probabilidad de colisión simultánea es mínima.
2. **Desacoplamiento de Efectos Secundarios:** El envío de correos electrónicos se delega a una cola en memoria (`EmailQueue`) procesada en segundo plano, evitando que la latencia de red del servidor SMTP mantenga abiertas transacciones o bloqueos en la base de datos.

---

### 4. Otras Decisiones de Diseño Relevantes

* **Patrón Result (`DomainError`) frente a Excepciones de Negocio:** Los errores esperados del dominio (matrícula duplicada, transición de estado inválida, menor de edad, coche con reservas vivas en taller) devuelven objetos `DomainError` tipados que se traducen limpiamente a códigos HTTP (`400`, `401`, `403`, `404`, `409`), reservando el `GlobalExceptionHandler` únicamente para fallos inesperados de infraestructura.
* **Separación estricta Entidad vs. DTO:** Las entidades de EF Core nunca se exponen directamente en los controladores. Esto protege datos sensibles (como `ClaveHash` o `NumeroTarjetaCifrado`), evita referencias circulares en JSON y permite aplicar validaciones de formato en los DTOs de entrada.
* **Generación de Factura PDF bajo demanda (`RF-47`):** Las facturas se generan al vuelo en el momento de la descarga a partir de las líneas congeladas de la reserva confirmada/finalizada, garantizando que cualquier modificación previa de fechas quede reflejada con exactitud fiscal sin ocupar almacenamiento innecesario.
