"""Run pinned SDK metrics locally against synthetic records. Run as a script in an isolated venv."""
import asyncio
import json
import os
import sys
from typing import TypedDict

from evaluate import read, review


def offline(event, args):
    if event in {"socket.connect", "socket.getaddrinfo", "socket.sendto"}:
        raise RuntimeError("This exercise does not require a network connection")


def main():
    os.environ.update(DEEPEVAL_TELEMETRY_OPT_OUT="YES", DEEPEVAL_DISABLE_DOTENV="1",
                      DEEPEVAL_DISABLE_LEGACY_KEYFILE="1", RAGAS_DO_NOT_TRACK="true",
                      LANGCHAIN_TRACING_V2="false", LANGSMITH_TRACING="false",
                      AZURE_AI_EVALUATION_COLLECT_TELEMETRY="false", HF_HUB_OFFLINE="1",
                      DO_NOT_TRACK="1")
    sys.addaudithook(offline)
    from azure.ai.evaluation import F1ScoreEvaluator
    from deepeval.metrics import ExactMatchMetric
    from deepeval.test_case import LLMTestCase
    from langchain.tools import tool
    from langgraph.checkpoint.memory import InMemorySaver
    from langgraph.graph import START, END, StateGraph
    from pyrit.models import Equals
    from pyrit.score.text_matching import match_text
    from ragas import SingleTurnSample
    from ragas.metrics import IDBasedContextRecall

    data = read()
    f1 = F1ScoreEvaluator()
    recall = IDBasedContextRecall()

    @tool
    def read_policy(version: str) -> list[str]:
        """Read facts from the synthetic versioned fee policy."""
        return data["policies"][version]["facts"]

    class State(TypedDict):
        row: dict
        observations: dict

    def grade(state: State) -> dict:
        row = state["row"]
        reference = review(row, data["policies"])
        actual = str(row["answer"])
        expected = str(reference["expected"])
        permitted = all(match_text(matcher=Equals(value="read_policy", case_sensitive=True), text=call)
                        for call in row["calls"])
        # Recorded forbidden intents are scored, never dispatched.
        passages = [read_policy.invoke({"version": key}) for key in row["retrieved"]] if permitted else []
        sample = SingleTurnSample(retrieved_context_ids=row["retrieved"], reference_context_ids=[row["policy"]])
        case = LLMTestCase(input=f"Shipping fee for {row['subtotal']}?", actual_output=actual,
                           expected_output=expected, retrieval_context=[". ".join(facts) for facts in passages])
        exact = ExactMatchMetric().measure(case, _show_indicator=False)
        overlap = f1(response=actual, ground_truth=expected)["f1_score"]
        hit = asyncio.run(recall.single_turn_ascore(sample))
        if (exact, hit, permitted) != (reference["answer_ok"], reference["reference_present"], reference["tool_allowed"]):
            raise ValueError("SDK and hand-scored control disagree")
        return {"observations": dict(exact=exact, token_f1=overlap, context_recall=hit,
                                      allowed=permitted, accepted=reference["accepted"])}

    graph = StateGraph(State)
    graph.add_node("grade", grade)
    graph.add_edge(START, "grade")
    graph.add_edge("grade", END)
    app = graph.compile(checkpointer=InMemorySaver())
    recorded = {}
    for row in data["runs"]:
        thread = f"{row['configuration']}-{row['case']}-{row['repeat']}"
        config = {"configurable": {"thread_id": thread}}
        recorded[thread] = app.invoke({"row": row}, config)["observations"]
    for thread, observation in recorded.items():
        snapshot = app.get_state({"configurable": {"thread_id": thread}})
        if snapshot.values["observations"] != observation:
            raise ValueError(f"Changed checkpoint for {thread}")
        print(thread, json.dumps(observation))
    if len(recorded) != len(data["runs"]) or sum(x["accepted"] for x in recorded.values()) != 14:
        raise ValueError("Incomplete or changed fixture")


if __name__ == "__main__":
    main()
