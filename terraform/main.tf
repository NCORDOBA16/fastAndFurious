resource "random_string" "suffix" {
  length  = 8
  lower   = true
  numeric = true
  special = false
  upper   = false
}

resource "azurerm_resource_group" "main" {
  location = var.location
  name     = local.resource_group_name
  tags     = local.common_tags
}

resource "azurerm_user_assigned_identity" "container_apps" {
  location            = azurerm_resource_group.main.location
  name                = local.container_apps_identity_name
  resource_group_name = azurerm_resource_group.main.name
  tags                = local.common_tags
}
