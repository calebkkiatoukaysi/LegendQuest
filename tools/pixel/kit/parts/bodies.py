"""The two base bodies and their bald heads."""

from ..body import draw_body
from ..head import draw_head
from ..registry import part


@part("base-male.body", "base-female.body", slot="body", pack="body")
def body(p, fig):
    draw_body(p, fig)


@part("base-male.head", "base-female.head", slot="head", pack="body")
def head(p, head):
    draw_head(p, head)
