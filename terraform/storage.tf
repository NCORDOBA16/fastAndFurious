resource "azurerm_storage_account" "main" {
  account_replication_type        = "LRS"
  account_tier                    = "Standard"
  allow_nested_items_to_be_public = false
  https_traffic_only_enabled      = true
  location                        = azurerm_resource_group.main.location
  min_tls_version                 = "TLS1_2"
  name                            = local.storage_account_name
  public_network_access_enabled   = true
  resource_group_name             = azurerm_resource_group.main.name
  tags                            = local.common_tags

  blob_properties {
    versioning_enabled = true

    container_delete_retention_policy {
      days = 7
    }

    delete_retention_policy {
      days = 7
    }
  }
}

resource "azurerm_storage_container" "auth_logs" {
  container_access_type = "private"
  name                  = local.auth_logs_container
  storage_account_id    = azurerm_storage_account.main.id
}

resource "azurerm_storage_container" "pdfs" {
  container_access_type = "private"
  name                  = local.pdf_container
  storage_account_id    = azurerm_storage_account.main.id
}

resource "azurerm_storage_management_policy" "main" {
  storage_account_id = azurerm_storage_account.main.id

  rule {
    enabled = true
    name    = "expire-auth-logs-and-pdfs-after-90-days"

    actions {
      base_blob {
        delete_after_days_since_modification_greater_than = 90
      }

      snapshot {
        delete_after_days_since_creation_greater_than = 90
      }

      version {
        delete_after_days_since_creation = 90
      }
    }

    filters {
      blob_types   = ["appendBlob", "blockBlob"]
      prefix_match = ["${local.auth_logs_container}/", "${local.pdf_container}/"]
    }
  }
}
