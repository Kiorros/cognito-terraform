output "instance_hostname" {
  description = "Private DNS name of the EC2 instance."
  value       = aws_cognito_user_pool.pool.endpoint
}
