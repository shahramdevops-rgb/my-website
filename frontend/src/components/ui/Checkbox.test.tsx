import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { Checkbox } from "./Checkbox";

describe("Checkbox", () => {
  it("is named by its label, described by its hint and toggled by clicking the label", () => {
    const onChange = vi.fn();
    render(<Checkbox label="Featured" hint="On the home page." onChange={onChange} />);

    const box = screen.getByRole("checkbox", { name: "Featured" });
    expect(box).toHaveAccessibleDescription("On the home page.");
    screen.getByText("Featured").click();
    expect(onChange).toHaveBeenCalledOnce();
    expect(box).toBeChecked();
  });
});
