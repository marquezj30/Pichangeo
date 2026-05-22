from flask import Flask, current_app, jsonify

from .auth import hash_password
from .config import Config
from .extensions import db
from .models import User


def create_app(config_object=Config):
    app = Flask(__name__)
    app.config.from_object(config_object)

    db.init_app(app)
    register_blueprints(app)
    register_cli(app)

    @app.get("/health")
    def health():
        return jsonify({"status": "ok"})

    if app.config["AUTO_CREATE_DB"]:
        with app.app_context():
            db.create_all()
            if app.config["AUTO_SEED_ADMIN"]:
                seed_default_admin()

    return app


def register_blueprints(app: Flask) -> None:
    from .routes.auth import bp as auth_bp
    from .routes.bookings import bp as bookings_bp
    from .routes.challenges import bp as challenges_bp
    from .routes.courts import bp as courts_bp
    from .routes.payments import bp as payments_bp
    from .routes.ratings import bp as ratings_bp
    from .routes.teams import bp as teams_bp
    from .routes.users import bp as users_bp

    app.register_blueprint(auth_bp)
    app.register_blueprint(users_bp)
    app.register_blueprint(courts_bp)
    app.register_blueprint(bookings_bp)
    app.register_blueprint(payments_bp)
    app.register_blueprint(teams_bp)
    app.register_blueprint(challenges_bp)
    app.register_blueprint(ratings_bp)


def seed_default_admin() -> None:
    email = current_app.config["DEFAULT_ADMIN_EMAIL"]
    if User.query.filter_by(email=email).first():
        return

    admin = User(
        username=current_app.config["DEFAULT_ADMIN_USERNAME"],
        name=current_app.config["DEFAULT_ADMIN_NAME"],
        email=email,
        password_hash=hash_password(current_app.config["DEFAULT_ADMIN_PASSWORD"]),
        role="admin",
        status="active",
    )
    db.session.add(admin)
    db.session.commit()


def register_cli(app: Flask) -> None:
    @app.cli.command("init-db")
    def init_db_command():
        db.create_all()
        print("Base de datos inicializada.")

    @app.cli.command("seed-admin")
    def seed_admin_command():
        seed_default_admin()
        print("Administrador inicial creado o ya existente.")
