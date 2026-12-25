Optional build-time trust anchor.
Put the PUBLIC key of your licence authority here as licence-authority.pem (PEM, "BEGIN PUBLIC KEY") and build the
release. A build that contains it accepts only licences signed by that authority and ignores any key file placed on
the server. Never put a private key here.
