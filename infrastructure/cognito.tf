resource "aws_cognito_user_pool" "pool" {
  name = "user-pool-dev"

  mfa_configuration = "OPTIONAL"
  software_token_mfa_configuration {
    enabled = true
  }

  account_recovery_setting {
    recovery_mechanism {
      name     = "verified_email"
      priority = 1
    }
    recovery_mechanism {
      name     = "verified_phone_number"
      priority = 2
    }
  }

  admin_create_user_config {
    allow_admin_create_user_only = true
  }

  password_policy {
    minimum_length = 12
    password_history_size = 3
    require_lowercase = true
    require_uppercase = true
    require_numbers = true
    require_symbols = true
  }
  
  username_configuration {
    case_sensitive = false
  }

  # deletion_protection = "ACTIVE"
}