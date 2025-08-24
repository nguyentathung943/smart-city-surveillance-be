# 🌆 Smart City Surveillance (SCS)

> 🚨 A **.NET 8 + Angular** full-stack system for managing facilities, cameras, incidents, and security staff in a smart city context.

---

## ⚡ Technologies Used

* 🖥️ **.NET 8 (Minimal API)**
* 🗄️ **Entity Framework Core + PostgreSQL** (Migrations & Data Preload)
* 🐳 **Docker Compose** → Runs PostgreSQL + pgAdmin
* 📧 **AWS SES SDK** → Email notifications
* 🔀 **MediatR** → CQRS / Request-Response pattern
* ✅ **FluentValidation** → Strongly typed request validation
* 🧪 **xUnit + MOQ** → Unit testing (controllers & handlers)

---

## 🔐 Features

* **Authentication & Authorization**

  * 🔑 JWT authentication (via Staff Number)
  * 🛡️ Role-based access control (RBAC)

* **Incident Workflow (Pub/Sub using Outbox Pattern)**

  * Incident raised → queued in **Outbox**
  * Background job dispatches **Security Guard**
  * Guard receives **email with URL** to respond
  * Guard can upload **images/videos** as incident attachments

* **📡 Streaming Support**
  * HLS streaming resource as an assumption for camera live feed

* **🌍 CORS Support**

  * Cross-Origin requests enabled

* **📖 Swagger API Docs**

  * Interactive API docs auto-generated
---

## 🚀 Getting Started

### ✅ Prerequisites

* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* [Docker Desktop](https://www.docker.com/products/docker-desktop/)
* [Visual Studio](https://visualstudio.microsoft.com/)
* **AWS CLI** (for AWS SES integration)  
  - Install from: [AWS CLI v2](https://docs.aws.amazon.com/cli/latest/userguide/install-cliv2.html)  
  - Configure your AWS account:  
    ```bash
    aws configure
    ```
    Provide your:  
    - **AWS Access Key ID**  
    - **AWS Secret Access Key**  
    - **Default region** (e.g., `ap-southeast-1`)  
    - **Output format** (default: `json`)  
---

### ▶️ Run the Project

1. **Start database services**

   ```bash
   docker-compose up
   ```

2. **Access pgAdmin** → [http://localhost:8080/](http://localhost:8080/)

   * Username: `admin@admin.com`
   * Password: `admin`
   * Hostname: `Postgres`
   * DB Port: `5432`
   * DB User: `admin`
   * DB Password: `admin`

3. From **Package Manager Console**, Select **SmartCitySurveillance.Domain** as default project and apply the Migration

   ```bash
   Update-Database
   ```

4. Select profile **SCS** in **Visual Studio** and Start Project

---

## 📦 Default Seed Data

When you set up the SCS system, the following data is **preloaded**:
![System Diagram](data-preload.png)


| Entity      | Details                                                                 |
|-------------|-------------------------------------------------------------------------|
| 🏢 **Facilities** | • **VCC** <br> • **SG STE**                                             |
| 🎥 **Cameras**    | • **VCC** → Lobby 01, Stair 01, Gate 01, Gate 02 <br> • **SG STE** → Lobby 01, Stair 01, Gate 01, Gate 02 |
| 👥 **Users**      | • 👨‍💼 **Operator** (`OP001`) → Access to **all Facilities & Cameras** <br> • 👮 **Security Guard** (`SG001`) → Access to **all 4 Cameras in VCC** <br> • 👮 **Security Guard** (`SG002`) → Access to **all 4 Cameras in SG STE** |
