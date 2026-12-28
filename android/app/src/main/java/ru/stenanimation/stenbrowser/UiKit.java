package ru.stenanimation.stenbrowser;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.ColorFilter;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.PixelFormat;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.RippleDrawable;
import android.content.res.ColorStateList;
import android.util.TypedValue;

public final class UiKit {
    private static Typeface sFontReg, sFontMed, sFontBold;

    public static Typeface fontRegular(Context ctx) {
        if (sFontReg == null) {
            try { sFontReg = Typeface.createFromAsset(ctx.getAssets(), "fonts/Onest-Regular.ttf"); }
            catch (Exception e) { sFontReg = Typeface.SANS_SERIF; }
        }
        return sFontReg;
    }

    public static Typeface fontMedium(Context ctx) {
        if (sFontMed == null) {
            try { sFontMed = Typeface.createFromAsset(ctx.getAssets(), "fonts/Onest-Medium.ttf"); }
            catch (Exception e) { sFontMed = fontRegular(ctx); }
        }
        return sFontMed;
    }

    public static Typeface fontBold(Context ctx) {
        if (sFontBold == null) {
            try { sFontBold = Typeface.createFromAsset(ctx.getAssets(), "fonts/Onest-Bold.ttf"); }
            catch (Exception e) { sFontBold = Typeface.create(fontRegular(ctx), Typeface.BOLD); }
        }
        return sFontBold;
    }

    public static int dp(Context ctx, float v) {
        return Math.round(TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, v, ctx.getResources().getDisplayMetrics()));
    }

    public static GradientDrawable roundRect(int fill, float radiusPx, int strokeColor, int strokePx) {
        GradientDrawable d = new GradientDrawable();
        d.setColor(fill);
        d.setCornerRadius(radiusPx);
        if (strokePx > 0) d.setStroke(strokePx, strokeColor);
        return d;
    }

    public static Drawable ripple(int fill, float radiusPx, int rippleColor) {
        GradientDrawable content = roundRect(fill, radiusPx, 0, 0);
        return new RippleDrawable(ColorStateList.valueOf(rippleColor), content, null);
    }

    /** Lightweight crisp vector icons drawn with Canvas — zero XML bloat. */
    public static final class IconDrawable extends Drawable {
        public static final int HOME = 1, PLUS = 2, MENU = 3, BACK = 4, FWD = 5,
                RELOAD = 6, LOCK = 7, SEARCH = 8, STAR = 9, SHIELD = 10, CLOSE = 11, SHARE = 12,
                STAR_FILLED = 13, BOOKMARK = 14, HISTORY = 15, DOWNLOAD = 16, TRANSLATE = 17, EDIT = 18;

        private final int kind;
        private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path path = new Path();

        public IconDrawable(int kind, int color, float strokeDp, Context ctx) {
            this.kind = kind;
            paint.setColor(color);
            paint.setStyle(kind == STAR ? Paint.Style.STROKE : Paint.Style.STROKE);
            paint.setStrokeWidth(dp(ctx, strokeDp));
            paint.setStrokeCap(Paint.Cap.ROUND);
            paint.setStrokeJoin(Paint.Join.ROUND);
        }

        public void setColor(int color) {
            paint.setColor(color);
            invalidateSelf();
        }

        @Override
        public void draw(Canvas c) {
            float w = getBounds().width();
            float h = getBounds().height();
            float s = Math.min(w, h);
            float ox = (w - s) / 2f;
            float oy = (h - s) / 2f;
            c.save();
            c.translate(ox, oy);
            float sc = s / 24f;
            path.reset();

            switch (kind) {
                case HOME:
                    path.moveTo(3 * sc, 11 * sc);
                    path.lineTo(12 * sc, 3.5f * sc);
                    path.lineTo(21 * sc, 11 * sc);
                    path.moveTo(5.5f * sc, 9.5f * sc);
                    path.lineTo(5.5f * sc, 20 * sc);
                    path.lineTo(18.5f * sc, 20 * sc);
                    path.lineTo(18.5f * sc, 9.5f * sc);
                    c.drawPath(path, paint);
                    break;
                case PLUS:
                    c.drawLine(12 * sc, 5 * sc, 12 * sc, 19 * sc, paint);
                    c.drawLine(5 * sc, 12 * sc, 19 * sc, 12 * sc, paint);
                    break;
                case MENU:
                    paint.setStyle(Paint.Style.FILL);
                    c.drawCircle(12 * sc, 6 * sc, 1.8f * sc, paint);
                    c.drawCircle(12 * sc, 12 * sc, 1.8f * sc, paint);
                    c.drawCircle(12 * sc, 18 * sc, 1.8f * sc, paint);
                    paint.setStyle(Paint.Style.STROKE);
                    break;
                case BACK:
                    path.moveTo(15 * sc, 5 * sc);
                    path.lineTo(8 * sc, 12 * sc);
                    path.lineTo(15 * sc, 19 * sc);
                    c.drawPath(path, paint);
                    break;
                case FWD:
                    path.moveTo(9 * sc, 5 * sc);
                    path.lineTo(16 * sc, 12 * sc);
                    path.lineTo(9 * sc, 19 * sc);
                    c.drawPath(path, paint);
                    break;
                case RELOAD:
                    c.drawArc(4.5f * sc, 4.5f * sc, 19.5f * sc, 19.5f * sc, -60, 290, false, paint);
                    path.moveTo(16.5f * sc, 3.8f * sc);
                    path.lineTo(19.5f * sc, 7.6f * sc);
                    path.lineTo(14.8f * sc, 8.6f * sc);
                    c.drawPath(path, paint);
                    break;
                case LOCK:
                    c.drawRoundRect(6 * sc, 11 * sc, 18 * sc, 20 * sc, 2.2f * sc, 2.2f * sc, paint);
                    c.drawArc(8 * sc, 4.5f * sc, 16 * sc, 14 * sc, 180, 180, false, paint);
                    break;
                case SEARCH:
                    c.drawCircle(10.8f * sc, 10.8f * sc, 6 * sc, paint);
                    c.drawLine(15.3f * sc, 15.3f * sc, 20 * sc, 20 * sc, paint);
                    break;
                case SHIELD:
                    path.moveTo(12 * sc, 3 * sc);
                    path.lineTo(19.5f * sc, 6 * sc);
                    path.lineTo(19.5f * sc, 12 * sc);
                    path.quadTo(19.5f * sc, 18 * sc, 12 * sc, 21 * sc);
                    path.quadTo(4.5f * sc, 18 * sc, 4.5f * sc, 12 * sc);
                    path.lineTo(4.5f * sc, 6 * sc);
                    path.close();
                    c.drawPath(path, paint);
                    break;
                case CLOSE:
                    c.drawLine(6 * sc, 6 * sc, 18 * sc, 18 * sc, paint);
                    c.drawLine(18 * sc, 6 * sc, 6 * sc, 18 * sc, paint);
                    break;
                case SHARE:
                    c.drawCircle(18 * sc, 5 * sc, 2.5f * sc, paint);
                    c.drawCircle(6 * sc, 12 * sc, 2.5f * sc, paint);
                    c.drawCircle(18 * sc, 19 * sc, 2.5f * sc, paint);
                    c.drawLine(8.2f * sc, 10.8f * sc, 15.8f * sc, 6.2f * sc, paint);
                    c.drawLine(8.2f * sc, 13.2f * sc, 15.8f * sc, 17.8f * sc, paint);
                    break;
                case STAR:
                case STAR_FILLED:
                    path.moveTo(12 * sc, 3.2f * sc);
                    path.lineTo(14.7f * sc, 8.7f * sc);
                    path.lineTo(20.8f * sc, 9.6f * sc);
                    path.lineTo(16.4f * sc, 13.9f * sc);
                    path.lineTo(17.4f * sc, 20f * sc);
                    path.lineTo(12 * sc, 17.1f * sc);
                    path.lineTo(6.6f * sc, 20f * sc);
                    path.lineTo(7.6f * sc, 13.9f * sc);
                    path.lineTo(3.2f * sc, 9.6f * sc);
                    path.lineTo(9.3f * sc, 8.7f * sc);
                    path.close();
                    if (kind == STAR_FILLED) {
                        paint.setStyle(Paint.Style.FILL_AND_STROKE);
                        c.drawPath(path, paint);
                        paint.setStyle(Paint.Style.STROKE);
                    } else {
                        c.drawPath(path, paint);
                    }
                    break;
                case BOOKMARK:
                    path.moveTo(6 * sc, 4 * sc);
                    path.lineTo(18 * sc, 4 * sc);
                    path.lineTo(18 * sc, 20.5f * sc);
                    path.lineTo(12 * sc, 16 * sc);
                    path.lineTo(6 * sc, 20.5f * sc);
                    path.close();
                    c.drawPath(path, paint);
                    break;
                case HISTORY:
                    c.drawArc(4 * sc, 4 * sc, 20 * sc, 20 * sc, -135, 295, false, paint);
                    path.moveTo(4 * sc, 4.5f * sc);
                    path.lineTo(4 * sc, 9 * sc);
                    path.lineTo(8.5f * sc, 9 * sc);
                    path.moveTo(12 * sc, 7.5f * sc);
                    path.lineTo(12 * sc, 12.2f * sc);
                    path.lineTo(15.2f * sc, 14.2f * sc);
                    c.drawPath(path, paint);
                    break;
                case DOWNLOAD:
                    c.drawLine(12 * sc, 4 * sc, 12 * sc, 15 * sc, paint);
                    path.moveTo(7.5f * sc, 10.5f * sc);
                    path.lineTo(12 * sc, 15 * sc);
                    path.lineTo(16.5f * sc, 10.5f * sc);
                    path.moveTo(4.5f * sc, 19.5f * sc);
                    path.lineTo(19.5f * sc, 19.5f * sc);
                    c.drawPath(path, paint);
                    break;
                case TRANSLATE:
                    path.moveTo(4 * sc, 7 * sc);
                    path.lineTo(12 * sc, 7 * sc);
                    path.moveTo(8 * sc, 4.5f * sc);
                    path.lineTo(8 * sc, 7 * sc);
                    path.moveTo(10.5f * sc, 7 * sc);
                    path.quadTo(9.5f * sc, 13 * sc, 4.5f * sc, 15.5f * sc);
                    path.moveTo(5.8f * sc, 10 * sc);
                    path.lineTo(10.2f * sc, 14.8f * sc);
                    path.moveTo(12.8f * sc, 19.5f * sc);
                    path.lineTo(16.3f * sc, 10.5f * sc);
                    path.lineTo(19.8f * sc, 19.5f * sc);
                    path.moveTo(14.1f * sc, 16.5f * sc);
                    path.lineTo(18.5f * sc, 16.5f * sc);
                    c.drawPath(path, paint);
                    break;
                case EDIT:
                    path.moveTo(4 * sc, 20 * sc);
                    path.lineTo(5 * sc, 15.5f * sc);
                    path.lineTo(15.5f * sc, 5 * sc);
                    path.lineTo(19 * sc, 8.5f * sc);
                    path.lineTo(8.5f * sc, 19 * sc);
                    path.close();
                    c.drawPath(path, paint);
                    break;
                default:
                    break;
            }
            c.restore();
        }

        @Override public void setAlpha(int alpha) { paint.setAlpha(alpha); }
        @Override public void setColorFilter(ColorFilter cf) { paint.setColorFilter(cf); }
        @Override public int getOpacity() { return PixelFormat.TRANSLUCENT; }
    }

    /** Exact StenBrowser yellow rounded-square mark with the black S bolt path. */
    public static final class BrandMarkDrawable extends Drawable {
        private final Paint bg = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Paint fg = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path mark = new Path();
        private final boolean rounded;

        public BrandMarkDrawable(int accent, boolean rounded) {
            this.rounded = rounded;
            bg.setColor(accent);
            bg.setStyle(Paint.Style.FILL);
            fg.setColor(0xFF20201D);
            fg.setStyle(Paint.Style.FILL);
        }

        @Override
        public void draw(Canvas c) {
            float w = getBounds().width();
            float h = getBounds().height();
            float s = Math.min(w, h);
            float ox = (w - s) / 2f;
            float oy = (h - s) / 2f;
            c.save();
            c.translate(ox, oy);
            if (rounded) {
                float r = s * 0.22f;
                c.drawRoundRect(0, 0, s, s, r, r, bg);
            }
            float pad = s * (rounded ? 0.115f : 0f);
            float m = (s - pad * 2f) / 64f;
            c.translate(pad, pad);
            mark.reset();
            mark.moveTo(62 * m, 6 * m);
            mark.lineTo(53 * m, 20 * m);
            mark.lineTo(25 * m, 20 * m);
            mark.lineTo(55 * m, 29 * m);
            mark.quadTo(62 * m, 31 * m, 58 * m, 38 * m);
            mark.lineTo(50 * m, 51 * m);
            mark.quadTo(46 * m, 58 * m, 38 * m, 58 * m);
            mark.lineTo(1 * m, 58 * m);
            mark.lineTo(10 * m, 44 * m);
            mark.lineTo(39 * m, 44 * m);
            mark.lineTo(9 * m, 35 * m);
            mark.quadTo(2 * m, 33 * m, 6 * m, 26 * m);
            mark.lineTo(14 * m, 13 * m);
            mark.quadTo(18 * m, 6 * m, 26 * m, 6 * m);
            mark.close();
            if (!rounded) fg.setColor(bg.getColor());
            c.drawPath(mark, fg);
            c.restore();
        }

        @Override public void setAlpha(int alpha) { bg.setAlpha(alpha); fg.setAlpha(alpha); }
        @Override public void setColorFilter(ColorFilter cf) { bg.setColorFilter(cf); fg.setColorFilter(cf); }
        @Override public int getOpacity() { return PixelFormat.TRANSLUCENT; }
    }
}
