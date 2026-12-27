resource "azurerm_container_app_environment" "main" {
  location                   = azurerm_resource_group.main.location
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id
  logs_destination           = "log-analytics"
  name                       = "cae-${local.name_prefix}"
  public_network_access      = "Enabled"
  resource_group_name        = azurerm_resource_group.main.name
  tags                       = local.common_tags
}

resource "azurerm_container_app" "api" {
  container_app_environment_id = azurerm_container_app_environment.main.id
  name                         = "ca-${local.name_prefix}-api"
  resource_group_name          = azurerm_resource_group.main.name
  revision_mode                = "Single"
  tags                         = local.common_tags

  identity {
    identity_ids = [azurerm_user_assigned_identity.container_apps.id]
    type         = "UserAssigned"
  }

  ingress {
    allow_insecure_connections = false
    external_enabled           = true
    target_port                = 8080
    transport                  = "auto"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  secret {
    name  = "applicationinsights-connection-string"
    value = azurerm_application_insights.main.connection_string
  }

  secret {
    name  = "jwt-secret"
    value = var.jwt_secret
  }

  secret {
    name  = "seed-password"
    value = var.seed_password
  }

  secret {
    name  = "servicebus-connection-string"
    value = azurerm_servicebus_namespace.main.default_primary_connection_string
  }

  secret {
    name  = "sql-connection-ciphertext"
    value = var.connectionstring_ciphertext
  }

  secret {
    name  = "sql-connection-aes-key"
    value = var.connectionstring_aes_key
  }

  secret {
    name  = "storage-connection-string"
    value = azurerm_storage_account.main.primary_connection_string
  }

  template {
    max_replicas = 2
    min_replicas = 1

    container {
      cpu    = 0.5
      image  = local.api_image
      memory = "1Gi"
      name   = "api"

      env {
        name  = "ASPNETCORE_ENVIRONMENT"
        value = "Production"
      }

      env {
        name  = "ASPNETCORE_URLS"
        value = "http://+:8080"
      }

      env {
        name  = "AUTH_LOGS_CONTAINER"
        value = local.auth_logs_container
      }

      env {
        name  = "AUTH_RETRY_BASE_DELAY_MS"
        value = tostring(var.auth_retry_base_delay_ms)
      }

      env {
        name  = "AUTH_RETRY_MAX_ATTEMPTS"
        value = tostring(var.auth_retry_max_attempts)
      }

      env {
        name  = "COOKIE_SAMESITE"
        value = "None"
      }

      env {
        name  = "COOKIE_SECURE"
        value = "true"
      }

      env {
        name  = "CORS_ORIGINS"
        value = "https://ca-${local.name_prefix}-spa.${azurerm_container_app_environment.main.default_domain}"
      }

      env {
        name  = "JWT_AUDIENCE"
        value = var.jwt_audience
      }

      env {
        name  = "JWT_ISSUER"
        value = var.jwt_issuer
      }

      env {
        name        = "JWT_SECRET"
        secret_name = "jwt-secret"
      }

      env {
        name  = "PDF_CONTAINER"
        value = local.pdf_container
      }

      env {
        name  = "SEED_USERNAME"
        value = var.seed_username
      }

      env {
        name        = "SEED_PASSWORD"
        secret_name = "seed-password"
      }

      env {
        name        = "APPLICATIONINSIGHTS_CONNECTION_STRING"
        secret_name = "applicationinsights-connection-string"
      }

      env {
        name        = "CONNECTIONSTRING_CIPHERTEXT"
        secret_name = "sql-connection-ciphertext"
      }

      env {
        name        = "CONNECTIONSTRING_AES_KEY"
        secret_name = "sql-connection-aes-key"
      }

      env {
        name        = "SERVICEBUS_CONNECTION_STRING"
        secret_name = "servicebus-connection-string"
      }

      env {
        name        = "AZURE_STORAGE_CONNECTION_STRING"
        secret_name = "storage-connection-string"
      }

      env {
        name  = "SWAGGER_ENABLED"
        value = var.swagger_enabled ? "true" : "false"
      }

      dynamic "readiness_probe" {
        for_each = var.use_placeholder_images ? [] : [1]

        content {
          path      = "/health/ready"
          port      = 8080
          transport = "HTTP"
        }
      }

      dynamic "startup_probe" {
        for_each = var.use_placeholder_images ? [] : [1]

        content {
          failure_count_threshold = 30
          interval_seconds        = 10
          path                    = "/health/ready"
          port                    = 8080
          timeout                 = 5
          transport               = "HTTP"
        }
      }
    }
  }

  dynamic "registry" {
    for_each = var.use_placeholder_images ? [] : [1]

    content {
      identity = azurerm_user_assigned_identity.container_apps.id
      server   = azurerm_container_registry.main.login_server
    }
  }

  depends_on = [
    data.azurerm_mssql_database.existing,
    azurerm_role_assignment.acr_pull,
  ]
}

resource "azurerm_container_app" "spa" {
  container_app_environment_id = azurerm_container_app_environment.main.id
  name                         = "ca-${local.name_prefix}-spa"
  resource_group_name          = azurerm_resource_group.main.name
  revision_mode                = "Single"
  tags                         = local.common_tags

  identity {
    identity_ids = [azurerm_user_assigned_identity.container_apps.id]
    type         = "UserAssigned"
  }

  ingress {
    allow_insecure_connections = false
    external_enabled           = true
    target_port                = 80
    transport                  = "auto"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    max_replicas = 2
    min_replicas = 1

    container {
      cpu    = 0.25
      image  = local.spa_image
      memory = "0.5Gi"
      name   = "spa"

      env {
        name  = "API_BASE_URL"
        value = "https://ca-${local.name_prefix}-api.${azurerm_container_app_environment.main.default_domain}"
      }
    }
  }

  dynamic "registry" {
    for_each = var.use_placeholder_images ? [] : [1]

    content {
      identity = azurerm_user_assigned_identity.container_apps.id
      server   = azurerm_container_registry.main.login_server
    }
  }

  depends_on = [azurerm_role_assignment.acr_pull]
}

resource "azurerm_container_app" "worker" {
  for_each = local.worker_images

  container_app_environment_id = azurerm_container_app_environment.main.id
  name                         = "ca-${local.name_prefix}-${each.key}"
  resource_group_name          = azurerm_resource_group.main.name
  revision_mode                = "Single"
  tags                         = local.common_tags

  identity {
    identity_ids = [azurerm_user_assigned_identity.container_apps.id]
    type         = "UserAssigned"
  }

  secret {
    name  = "applicationinsights-connection-string"
    value = azurerm_application_insights.main.connection_string
  }

  secret {
    name  = "servicebus-connection-string"
    value = azurerm_servicebus_namespace.main.default_primary_connection_string
  }

  secret {
    name  = "storage-connection-string"
    value = azurerm_storage_account.main.primary_connection_string
  }

  template {
    max_replicas = 2
    min_replicas = 1

    container {
      cpu    = 0.25
      image  = each.value
      memory = "0.5Gi"
      name   = each.key

      env {
        name        = "APPLICATIONINSIGHTS_CONNECTION_STRING"
        secret_name = "applicationinsights-connection-string"
      }

      env {
        name  = "AUTH_LOGS_CONTAINER"
        value = local.auth_logs_container
      }

      env {
        name        = "AZURE_STORAGE_CONNECTION_STRING"
        secret_name = "storage-connection-string"
      }

      env {
        name  = "PDF_CONTAINER"
        value = local.pdf_container
      }

      env {
        name        = "SERVICEBUS_CONNECTION_STRING"
        secret_name = "servicebus-connection-string"
      }

      env {
        name  = "SERVICEBUS_SUBSCRIPTION"
        value = each.key
      }

      env {
        name  = "SERVICEBUS_TOPIC"
        value = local.servicebus_subscriptions[each.key].topic
      }
    }
  }

  dynamic "registry" {
    for_each = var.use_placeholder_images ? [] : [1]

    content {
      identity = azurerm_user_assigned_identity.container_apps.id
      server   = azurerm_container_registry.main.login_server
    }
  }

  depends_on = [azurerm_role_assignment.acr_pull]
}
