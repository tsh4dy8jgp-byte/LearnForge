"""The tables of a recipe collection."""

from sqlalchemy import CheckConstraint, Column, ForeignKey, String, Table, UniqueConstraint
from sqlalchemy.orm import DeclarativeBase, Mapped, mapped_column, relationship


class Base(DeclarativeBase):
    pass


recipe_tag = Table(
    "recipe_tag",
    Base.metadata,
    Column("recipe_id", ForeignKey("recipe.id", ondelete="CASCADE"), primary_key=True),
    Column("tag_id", ForeignKey("tag.id", ondelete="CASCADE"), primary_key=True),
)


class Tag(Base):
    __tablename__ = "tag"

    id: Mapped[int] = mapped_column(primary_key=True)
    name: Mapped[str] = mapped_column(String(40), unique=True)


class Recipe(Base):
    """title (unique), minutes (at least 1), ingredients (belong to the recipe alone), tags (shared)."""

    __tablename__ = "recipe"

    id: Mapped[int] = mapped_column(primary_key=True)
    # lab:begin title, minutes, ingredients, tags and __table_args__ with a CheckConstraint. The shared tags use secondary=recipe_tag.
    # lab:give title: Mapped[str] = mapped_column(String(120))
    title: Mapped[str] = mapped_column(String(120), unique=True)
    minutes: Mapped[int]
    ingredients: Mapped[list["Ingredient"]] = relationship(back_populates="recipe", cascade="all, delete-orphan", order_by="Ingredient.id")
    tags: Mapped[list[Tag]] = relationship(secondary=recipe_tag, order_by=Tag.name)

    __table_args__ = (CheckConstraint("minutes >= 1", name="minutes_positive"),)
    # lab:end


class Ingredient(Base):
    """name, amount (a whole number), unit. A name occurs once in a recipe."""

    __tablename__ = "ingredient"

    id: Mapped[int] = mapped_column(primary_key=True)
    # lab:begin recipe_id, recipe, name, amount, unit and __table_args__ with a UniqueConstraint
    # lab:give recipe_id: Mapped[int] = mapped_column(ForeignKey("recipe.id"))
    recipe_id: Mapped[int] = mapped_column(ForeignKey("recipe.id", ondelete="CASCADE"), index=True)
    recipe: Mapped[Recipe] = relationship(back_populates="ingredients")
    name: Mapped[str] = mapped_column(String(80))
    amount: Mapped[int]
    unit: Mapped[str] = mapped_column(String(10))

    __table_args__ = (UniqueConstraint("recipe_id", "name"),)
    # lab:end
