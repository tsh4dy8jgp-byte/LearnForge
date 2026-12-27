"""Everything the application does with recipes. Each function receives a session and does not commit."""

from sqlalchemy import func, select, update
from sqlalchemy.orm import Session, selectinload

from models import Ingredient, Recipe, Tag, recipe_tag


def tags_for(session: Session, names: list[str]) -> list[Tag]:
    """Tags in lower case, each once, in order. Existing tags are used again, missing ones are created."""
    # lab:begin One query for all names
    wanted = list(dict.fromkeys(name.strip().lower() for name in names if name.strip()))
    known = {tag.name: tag for tag in session.scalars(select(Tag).where(Tag.name.in_(wanted)))}
    return [known.get(name) or Tag(name=name) for name in wanted]
    # lab:end


def add_recipe(session: Session, title: str, minutes: int, ingredients: list[tuple[str, int, str]], tags: list[str] = []) -> Recipe:
    """Add a recipe and flush. ingredients: (name, amount, unit)."""
    # lab:begin session.flush() sends the INSERT, so that the id is known and rules are checked.
    recipe = Recipe(title=title, minutes=minutes, tags=tags_for(session, tags))
    recipe.ingredients = [Ingredient(name=name, amount=amount, unit=unit) for name, amount, unit in ingredients]
    session.add(recipe)
    session.flush()
    return recipe
    # lab:end


def find(session: Session, text: str | None = None, tag: str | None = None, minutes: int | None = None) -> list[Recipe]:
    """Recipes by title. text: part of the title, case does not matter. tag: exact name. minutes: at most."""
    # lab:begin Start with select(Recipe) and add where() for each given filter. icontains(text, autoescape=True) treats % as a normal sign.
    query = select(Recipe).order_by(Recipe.title)
    if text:
        query = query.where(Recipe.title.icontains(text, autoescape=True))
    if tag:
        query = query.where(Recipe.tags.any(Tag.name == tag.lower()))
    if minutes is not None:
        query = query.where(Recipe.minutes <= minutes)
    return list(session.scalars(query))
    # lab:end


def overview(session: Session) -> list[tuple[str, int, list[str]]]:
    """(title, number of ingredients, names of the tags) for all recipes by title. At most three queries."""
    # lab:begin
    query = select(Recipe).options(selectinload(Recipe.ingredients), selectinload(Recipe.tags)).order_by(Recipe.title)
    return [(recipe.title, len(recipe.ingredients), [tag.name for tag in recipe.tags]) for recipe in session.scalars(query)]
    # lab:end


def rename_tag(session: Session, old: str, new: str) -> None:
    """Rename a tag. If the new name exists, all recipes of the old tag get the existing one, and the old tag disappears.

    Raise LookupError if there is no tag with the old name.
    """
    # lab:begin A recipe may have both tags already.
    source = session.scalar(select(Tag).where(Tag.name == old))
    if source is None:
        raise LookupError(old)
    target = session.scalar(select(Tag).where(Tag.name == new))
    if target is None:
        source.name = new
    elif target is not source:
        for recipe in session.scalars(select(Recipe).where(Recipe.tags.contains(source)).options(selectinload(Recipe.tags))).all():
            recipe.tags.remove(source)
            if target not in recipe.tags:
                recipe.tags.append(target)
        session.flush()
        session.delete(source)
    session.flush()
    # lab:end


def shopping_list(session: Session, recipe_ids: list[int]) -> list[tuple[str, int, str]]:
    """(name, total amount, unit) for these recipes, by name and unit. One query that adds up in the database."""
    # lab:begin func.sum and group_by
    total = func.sum(Ingredient.amount)
    query = select(Ingredient.name, total, Ingredient.unit).where(Ingredient.recipe_id.in_(recipe_ids))
    return [tuple(row) for row in session.execute(query.group_by(Ingredient.name, Ingredient.unit).order_by(Ingredient.name, Ingredient.unit))]
    # lab:end


def slow_down(session: Session, tag: str, percent: int) -> int:
    """Increase the minutes of all recipes with a tag by some percent, rounded down. Return how many changed. One command."""
    # lab:begin update(Recipe).where(...).values(...). result.rowcount tells the number.
    tagged = select(recipe_tag.c.recipe_id).join(Tag, Tag.id == recipe_tag.c.tag_id).where(Tag.name == tag)
    return session.execute(update(Recipe).where(Recipe.id.in_(tagged)).values(minutes=Recipe.minutes + Recipe.minutes * percent // 100)).rowcount
    # lab:end


def delete_recipe(session: Session, recipe_id: int) -> bool:
    """Delete a recipe with its ingredients. Tags stay. Return False if there is no such recipe."""
    # lab:begin
    recipe = session.get(Recipe, recipe_id)
    if recipe is None:
        return False
    session.delete(recipe)
    session.flush()
    return True
    # lab:end
