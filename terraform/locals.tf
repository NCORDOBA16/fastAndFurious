locals {
  acr_name            = "acr${var.project_name}${var.environment}${random_string.suffix.result}"
  api_image           = var.use_placeholder_images ? local.placeholder_image : "${azurerm_container_registry.main.login_server}/api:${var.container_image_tag}"
  auth_logs_container = "auth-logs"
  common_tags = merge(var.tags, {
    Environment = var.environment
    ManagedBy   = "Terraform"
    Project     = "FastAndFurious"
  })
  container_apps_identity_name = "id-${var.project_name}-${var.environment}-apps"
  name_prefix                  = "${var.project_name}-${var.environment}"
  pdf_container                = "pdfs"
  placeholder_image            = "mcr.microsoft.com/azuredocs/containerapps-helloworld:latest"
  resource_group_name          = "rg-${local.name_prefix}"
  servicebus_namespace_name    = "sb-${local.name_prefix}-${random_string.suffix.result}"
  servicebus_subscriptions = {
    auditoria = {
      topic = "venta-registrada"
    }
    dian = {
      topic = "pdf-generado"
    }
    notificacion = {
      topic = "factura-validada"
    }
    pdf = {
      topic = "venta-registrada"
    }
  }
  servicebus_topics = toset([
    "factura-validada",
    "pdf-generado",
    "venta-registrada",
  ])
  spa_image = var.use_placeholder_images ? local.placeholder_image : "${azurerm_container_registry.main.login_server}/spa:${var.container_image_tag}"
  sql_connection_string = join("", [
    "Server=tcp:${data.azurerm_mssql_server.existing.fully_qualified_domain_name},1433;",
    "Initial Catalog=${data.azurerm_mssql_database.existing.name};",
    "Persist Security Info=False;",
    "User ID=${var.sql_administrator_login};",
    "Password=${var.sql_administrator_password};",
    "MultipleActiveResultSets=False;",
    "Encrypt=True;",
    "TrustServerCertificate=False;",
    "Connection Timeout=30;",
  ])
  storage_account_name = "st${var.project_name}${var.environment}${random_string.suffix.result}"
  worker_images = {
    auditoria    = var.use_placeholder_images ? local.placeholder_image : "${azurerm_container_registry.main.login_server}/worker-audit:${var.container_image_tag}"
    dian         = var.use_placeholder_images ? local.placeholder_image : "${azurerm_container_registry.main.login_server}/worker-dian:${var.container_image_tag}"
    notificacion = var.use_placeholder_images ? local.placeholder_image : "${azurerm_container_registry.main.login_server}/worker-notification:${var.container_image_tag}"
    pdf          = var.use_placeholder_images ? local.placeholder_image : "${azurerm_container_registry.main.login_server}/worker-pdf:${var.container_image_tag}"
  }
}
