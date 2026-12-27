resource "azurerm_log_analytics_workspace" "main" {
  location            = azurerm_resource_group.main.location
  name                = "log-${local.name_prefix}"
  resource_group_name = azurerm_resource_group.main.name
  retention_in_days   = var.log_retention_days
  sku                 = "PerGB2018"
  tags                = local.common_tags
}

resource "azurerm_application_insights" "main" {
  application_type    = "web"
  location            = azurerm_resource_group.main.location
  name                = "appi-${local.name_prefix}"
  resource_group_name = azurerm_resource_group.main.name
  tags                = local.common_tags
  workspace_id        = azurerm_log_analytics_workspace.main.id
}
