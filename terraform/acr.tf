resource "azurerm_container_registry" "main" {
  admin_enabled                 = false
  location                      = azurerm_resource_group.main.location
  name                          = local.acr_name
  public_network_access_enabled = true
  resource_group_name           = azurerm_resource_group.main.name
  sku                           = var.acr_sku
  tags                          = local.common_tags
}

resource "azurerm_role_assignment" "acr_pull" {
  principal_id         = azurerm_user_assigned_identity.container_apps.principal_id
  role_definition_name = "AcrPull"
  scope                = azurerm_container_registry.main.id
}
