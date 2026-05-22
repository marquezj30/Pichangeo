from pichangeo import create_app
from pichangeo.auth import hash_password
from pichangeo.extensions import db
from pichangeo.models import User


class TestConfig:
    TESTING = True
    SQLALCHEMY_DATABASE_URI = "sqlite:///:memory:"
    SQLALCHEMY_TRACK_MODIFICATIONS = False
    JWT_SECRET_KEY = "test-secret"
    JWT_ISSUER = "BackPichangeoAPI"
    JWT_AUDIENCE = "BackPichangeoClients"
    JWT_ACCESS_TOKEN_MINUTES = 15
    JWT_REFRESH_TOKEN_DAYS = 7
    AUTO_CREATE_DB = False
    AUTO_SEED_ADMIN = False


def build_client():
    app = create_app(TestConfig)
    with app.app_context():
        db.create_all()
        db.session.add(
            User(
                username="admin",
                name="Administrador",
                email="admin@pichangeo.local",
                password_hash=hash_password("Admin123!"),
                role="admin",
                status="active",
            )
        )
        db.session.commit()
    return app.test_client()


def test_register_login_and_refresh_tokens():
    client = build_client()

    register = client.post(
        "/api/auth/register",
        json={
            "Username": "cliente",
            "Name": "Cliente Demo",
            "Email": "cliente@test.local",
            "Password": "Secret123!",
            "Phone": "999999999",
        },
    )
    assert register.status_code == 200

    login = client.post(
        "/api/auth/login",
        json={"Email": "cliente@test.local", "Password": "Secret123!"},
    )
    assert login.status_code == 200
    tokens = login.get_json()
    assert tokens["AccessToken"]
    assert tokens["RefreshToken"]

    refresh = client.post("/api/auth/refresh", json=tokens)
    assert refresh.status_code == 200
    refreshed = refresh.get_json()
    assert refreshed["AccessToken"]
    assert refreshed["RefreshToken"]
    assert refreshed["RefreshToken"] != tokens["RefreshToken"]


def test_users_requires_admin_role():
    client = build_client()

    client.post(
        "/api/auth/register",
        json={
            "Username": "cliente",
            "Name": "Cliente Demo",
            "Email": "cliente@test.local",
            "Password": "Secret123!",
        },
    )
    client_login = client.post(
        "/api/auth/login",
        json={"Email": "cliente@test.local", "Password": "Secret123!"},
    ).get_json()

    denied = client.get(
        "/api/users",
        headers={"Authorization": f"Bearer {client_login['AccessToken']}"},
    )
    assert denied.status_code == 403

    admin_login = client.post(
        "/api/auth/login",
        json={"Email": "admin@pichangeo.local", "Password": "Admin123!"},
    ).get_json()
    allowed = client.get(
        "/api/users",
        headers={"Authorization": f"Bearer {admin_login['AccessToken']}"},
    )
    assert allowed.status_code == 200
    assert len(allowed.get_json()) == 2
