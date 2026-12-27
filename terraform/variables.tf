variable "jwt_secret" {
  description = "HMAC-SHA256 signing key for JWT. Must be at least 32 characters. No default; pass via TF_VAR_jwt_secret or a local tfvars file that is not committed."
  type        = string
  sensitive   = true

  validation {
    condition     = length(var.jwt_secret) >= 32
    error_message = "jwt_secret must be at least 32 characters."
  }
}

variable "sql_administrator_password" {
  description = "Password of the existing Azure SQL administrator (adminDB by default). Used only to build the sensitive connection-string output. Terraform does not create or rotate the SQL server. No default; pass via TF_VAR_sql_administrator_password or a local tfvars file that is not committed."
  type        = string
  sensitive   = true

  validation {
    condition     = length(var.sql_administrator_password) >= 8
    error_message = "sql_administrator_password must be at least 8 characters."
  }
}

variable "connectionstring_aes_key" {
  description = "Base64 of the 32-byte AES-256-GCM key used to decrypt CONNECTIONSTRING_CIPHERTEXT. No default."
  type        = string
  sensitive   = true

  validation {
    condition     = length(var.connectionstring_aes_key) > 0
    error_message = "connectionstring_aes_key is required."
  }
}

variable "connectionstring_ciphertext" {
  description = "Base64 AES-256-GCM payload of the Azure SQL connection string. No default; generate with scripts/encrypt-connection-string.ps1."
  type        = string
  sensitive   = true

  validation {
    condition     = length(var.connectionstring_ciphertext) > 0
    error_message = "connectionstring_ciphertext is required."
  }
}

variable "acr_sku" {
  description = "Azure Container Registry SKU for the demo environment."
  type        = string
  default     = "Basic"

  validation {
    condition     = contains(["Basic", "Standard", "Premium"], var.acr_sku)
    error_message = "acr_sku must be Basic, Standard, or Premium."
  }
}

variable "auth_retry_base_delay_ms" {
  description = "Base delay in milliseconds for Polly retries on login, logout, and refresh."
  type        = number
  default     = 200

  validation {
    condition     = var.auth_retry_base_delay_ms > 0
    error_message = "auth_retry_base_delay_ms must be a positive integer."
  }
}

variable "auth_retry_max_attempts" {
  description = "Maximum Polly retry attempts for login, logout, and refresh."
  type        = number
  default     = 3

  validation {
    condition     = var.auth_retry_max_attempts > 0
    error_message = "auth_retry_max_attempts must be a positive integer."
  }
}

variable "container_image_tag" {
  description = "Image tag used when Container Apps pull API, SPA, and worker images from ACR."
  type        = string
  default     = "demo"
}

variable "environment" {
  description = "Single demo environment name. This root module deploys only the demo environment."
  type        = string
  default     = "demo"

  validation {
    condition     = var.environment == "demo"
    error_message = "environment must be demo. This test uses a single demonstration environment."
  }
}

variable "existing_sql_resource_group_name" {
  description = "Resource group of the existing Azure SQL server that this module reuses. Terraform reads this group and does not create it."
  type        = string
  default     = "rg-sql-dev-eastus"
}

variable "existing_sql_server_name" {
  description = "Name of the existing Azure SQL server that this module reuses. Terraform reads this server and does not create another one."
  type        = string
  default     = "sql-fastandfurious-dev"
}

variable "jwt_audience" {
  description = "JWT audience expected by the API."
  type        = string
  default     = "FastAndFurious.Spa"
}

variable "jwt_issuer" {
  description = "JWT issuer expected by the API."
  type        = string
  default     = "FastAndFurious"
}

variable "location" {
  description = "Azure region for all resources in the demo environment."
  type        = string
  default     = "eastus"
}

variable "log_retention_days" {
  description = "Retention in days for the Log Analytics workspace."
  type        = number
  default     = 30
}

variable "project_name" {
  description = "Short project token used in Azure resource names. Lowercase letters only."
  type        = string
  default     = "faf"

  validation {
    condition     = can(regex("^[a-z]{3,8}$", var.project_name))
    error_message = "project_name must be 3 to 8 lowercase letters."
  }
}

variable "seed_password" {
  description = "Password of the seeded operator user. Injected into the API container as SEED_PASSWORD."
  type        = string
  default     = "Operador.2026!"
  sensitive   = true
}

variable "seed_username" {
  description = "Username of the seeded operator user. Injected into the API container as SEED_USERNAME."
  type        = string
  default     = "operador"
}

variable "sql_administrator_login" {
  description = "Login of the existing Azure SQL administrator used in the connection-string output. Default matches the existing server."
  type        = string
  default     = "adminDB"
}

variable "sql_allowed_client_ips" {
  description = "Unused. This module does not create or change firewall rules on the existing Azure SQL server."
  type        = set(string)
  default     = []
  nullable    = false
}

variable "sql_database_name" {
  description = "Name of the existing Azure SQL database reused by the API. The API applies EF migrations and the idempotent seed against this database at startup."
  type        = string
  default     = "FastAndFurious"
}

variable "sql_sku_name" {
  description = "Unused. This module reuses the existing Azure SQL database and does not change its SKU."
  type        = string
  default     = "S0"
}

variable "swagger_enabled" {
  description = "When true, the API container receives SWAGGER_ENABLED=true. When the variable is omitted in the app, Swagger stays off."
  type        = bool
  default     = true
}

variable "tags" {
  description = "Additional tags merged onto every tagged Azure resource."
  type        = map(string)
  default     = {}
  nullable    = false
}

variable "use_placeholder_images" {
  description = "When true, Container Apps run the public Azure sample image so a later apply can succeed before API, SPA, and worker images are pushed to ACR. Set to false after images exist in ACR."
  type        = bool
  default     = true
}
