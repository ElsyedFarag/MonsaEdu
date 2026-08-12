import { useContext } from "react";
import { WishlistContext } from "./WishlistContext";

export function useWishlist() {
  const context = useContext(WishlistContext);
  if (!context) throw new Error("useWishlist لازم يتنادى جوه WishlistProvider");
  return context;
}
