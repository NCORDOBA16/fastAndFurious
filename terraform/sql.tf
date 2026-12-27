data "azurerm_resource_group" "existing_sql" {
  name = var.existing_sql_resource_group_name
}

data "azurerm_mssql_server" "existing" {
  name                = var.existing_sql_server_name
  resource_group_name = data.azurerm_resource_group.existing_sql.name
}

data "azurerm_mssql_database" "existing" {
  name      = var.sql_database_name
  server_id = data.azurerm_mssql_server.existing.id
}
