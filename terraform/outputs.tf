output "acr_login_server" {
  description = "Login server of the Azure Container Registry."
  value       = azurerm_container_registry.main.login_server
}

output "api_fqdn" {
  description = "Public HTTPS FQDN of the API Container App."
  value       = azurerm_container_app.api.ingress[0].fqdn
}

output "application_insights_name" {
  description = "Name of the Application Insights resource."
  value       = azurerm_application_insights.main.name
}

output "resource_group_name" {
  description = "Name of the demo resource group."
  value       = azurerm_resource_group.main.name
}

output "servicebus_namespace_name" {
  description = "Name of the Service Bus namespace."
  value       = azurerm_servicebus_namespace.main.name
}

output "spa_fqdn" {
  description = "Public HTTPS FQDN of the SPA Container App."
  value       = azurerm_container_app.spa.ingress[0].fqdn
}

output "sql_database_name" {
  description = "Name of the existing Azure SQL database reused by the API."
  value       = data.azurerm_mssql_database.existing.name
}

output "sql_server_fqdn" {
  description = "Fully qualified domain name of the existing Azure SQL server reused by this module."
  value       = data.azurerm_mssql_server.existing.fully_qualified_domain_name
}

output "sql_connection_string" {
  description = "Plain Azure SQL connection string. Encrypt it with scripts/encrypt-connection-string.ps1 before setting connectionstring_ciphertext. The API never receives this value."
  value       = local.sql_connection_string
  sensitive   = true
}

output "storage_account_name" {
  description = "Name of the Storage Account that holds auth-logs and saga PDFs."
  value       = azurerm_storage_account.main.name
}

output "worker_names" {
  description = "Container App names of the saga workers keyed by role."
  value = {
    for key, app in azurerm_container_app.worker : key => app.name
  }
}
