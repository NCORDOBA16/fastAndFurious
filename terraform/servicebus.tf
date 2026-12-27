resource "azurerm_servicebus_namespace" "main" {
  location                      = azurerm_resource_group.main.location
  minimum_tls_version           = "1.2"
  name                          = local.servicebus_namespace_name
  public_network_access_enabled = true
  resource_group_name           = azurerm_resource_group.main.name
  sku                           = "Standard"
  tags                          = local.common_tags
}

resource "azurerm_servicebus_topic" "main" {
  for_each = local.servicebus_topics

  name         = each.value
  namespace_id = azurerm_servicebus_namespace.main.id
}

resource "azurerm_servicebus_subscription" "main" {
  for_each = local.servicebus_subscriptions

  dead_lettering_on_message_expiration = true
  max_delivery_count                   = 10
  name                                 = each.key
  topic_id                             = azurerm_servicebus_topic.main[each.value.topic].id
}
