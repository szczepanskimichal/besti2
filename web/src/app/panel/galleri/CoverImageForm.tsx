import { setCoverImageAction } from "./actions";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import styles from "./page.module.css";

// "Bruk som forsidebilde": the mint pill under every photo except the cover; one tap, no question (easy to change back)
export default function CoverImageForm({ imageId }: { imageId: string }) {
    return (
        <form action={setCoverImageAction}>
            <input type="hidden" name="imageId" value={imageId}/>
            <SubmitButton className={styles.pillCover} pendingText="Lagrer…">Bruk som forsidebilde</SubmitButton>
        </form>
    );
}
